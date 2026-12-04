using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class CondicaoPagamentoService
    {
        private readonly Conexao _conexao;

        private const string SqlInserirParcela = @"
            INSERT INTO ""CondicoesPagamentoParcelas"" (""CodCondicao"", ""Numero"", ""Dias"", ""Percentual"")
            VALUES (@CodCondicao, @Numero, @Dias, @Percentual)";

        public CondicaoPagamentoService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<CondicaoPagamento>> GetCondicoesPagamentoAsync()
        {
            using var db = _conexao.Abrir();

            var condicoes = (await db.QueryAsync<CondicaoPagamento, FormasPagamento, CondicaoPagamento>(@"
                SELECT c.*, f.*
                FROM ""CondicoesPagamento"" c
                INNER JOIN ""FormasPagamento"" f ON f.""CodFormaPagamento"" = c.""CodFormaPagamento""
                ORDER BY c.""CodCondicao""",
                (condicao, forma) =>
                {
                    condicao.oFormaPagamento = forma;
                    return condicao;
                },
                splitOn: "CodFormaPagamento")).ToList();

            var parcelas = (await db.QueryAsync<CondicaoPagamentoParcela>(@"
                SELECT * FROM ""CondicoesPagamentoParcelas"" ORDER BY ""CodCondicao"", ""Numero""")).ToLookup(p => p.CodCondicao);

            foreach (var condicao in condicoes)
                condicao.Parcelas = parcelas[condicao.CodCondicao].ToList();

            return condicoes;
        }

        private static async Task Validar(IDbConnection db, CondicaoPagamento condicao)
        {
            if (await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""CondicoesPagamento""
                               WHERE LOWER(""Descricao"") = LOWER(@Descricao) AND ""CodCondicao"" <> @CodCondicao)", condicao))
                throw new Exception("Já existe uma condição de pagamento com essa descrição.");

            if (condicao.Parcelas == null || condicao.Parcelas.Count == 0)
                throw new Exception("A condição deve ter ao menos uma parcela.");

            if (condicao.Parcelas.Count != condicao.NumeroParcelas)
                throw new Exception($"O número de parcelas informado ({condicao.NumeroParcelas}) " +
                                    $"não corresponde às parcelas cadastradas ({condicao.Parcelas.Count}).");

            var totalPercentual = condicao.Parcelas.Sum(p => p.Percentual);
            if (totalPercentual != 100)
                throw new Exception($"A soma dos percentuais das parcelas deve ser 100%. " +
                                    $"Atual: {totalPercentual:F2}%.");

            if (condicao.Parcelas.Any(p => p.Percentual <= 0))
                throw new Exception("Todas as parcelas devem ter percentual maior que 0%.");

            if (condicao.Parcelas.Any(p => p.Dias < 0))
                throw new Exception("Os dias de vencimento das parcelas não podem ser negativos.");

            var diasOrdenados = condicao.Parcelas.OrderBy(p => p.Numero).Select(p => p.Dias).ToList();
            for (int i = 1; i < diasOrdenados.Count; i++)
            {
                if (diasOrdenados[i] < diasOrdenados[i - 1])
                    throw new Exception($"Os dias da parcela {i + 1} devem ser maiores ou iguais " +
                                        $"aos da parcela {i}.");
            }

            if (condicao.CodFormaPagamento == 0)
                throw new Exception("Selecione a forma de pagamento padrão da condição.");

            if (!await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""FormasPagamento"" WHERE ""CodFormaPagamento"" = @CodFormaPagamento)", condicao))
                throw new Exception("Forma de pagamento não encontrada.");

            if (condicao.Juros > 0 && condicao.Desconto > 0)
                throw new Exception("Não é permitido aplicar juros e desconto simultaneamente.");
        }

        public async Task AddCondicaoAsync(CondicaoPagamento condicao)
        {
            condicao.Descricao = condicao.Descricao?.ToUpper() ?? string.Empty;

            using var db = _conexao.Abrir();
            await Validar(db, condicao);

            condicao.DataCadastro = DateTime.UtcNow;
            condicao.DataUltimaAlteracao = DateTime.UtcNow;
            condicao.UsuarioUltimaAlteracao = "sistema";

            await db.OpenAsync();
            using var tx = await db.BeginTransactionAsync();

            condicao.CodCondicao = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""CondicoesPagamento""
                    (""Descricao"", ""NumeroParcelas"", ""PrimeiraParcela"", ""Juros"", ""Multa"", ""Desconto"",
                     ""CodFormaPagamento"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@Descricao, @NumeroParcelas, @PrimeiraParcela, @Juros, @Multa, @Desconto,
                     @CodFormaPagamento, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodCondicao""", condicao, tx);

            foreach (var parcela in condicao.Parcelas)
                parcela.CodCondicao = condicao.CodCondicao;

            await db.ExecuteAsync(SqlInserirParcela, condicao.Parcelas, tx);

            await tx.CommitAsync();
        }

        public async Task UpdateCondicaoAsync(CondicaoPagamento condicao)
        {
            condicao.Descricao = condicao.Descricao?.ToUpper() ?? string.Empty;

            using var db = _conexao.Abrir();
            await Validar(db, condicao);

            condicao.DataUltimaAlteracao = DateTime.UtcNow;
            condicao.UsuarioUltimaAlteracao = "sistema";

            await db.OpenAsync();
            using var tx = await db.BeginTransactionAsync();

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""CondicoesPagamento"" SET
                    ""Descricao"" = @Descricao,
                    ""NumeroParcelas"" = @NumeroParcelas,
                    ""PrimeiraParcela"" = @PrimeiraParcela,
                    ""Juros"" = @Juros,
                    ""Multa"" = @Multa,
                    ""Desconto"" = @Desconto,
                    ""CodFormaPagamento"" = @CodFormaPagamento,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodCondicao"" = @CodCondicao", condicao, tx);

            if (linhas == 0) throw new Exception("Condição não encontrada.");

            await db.ExecuteAsync(@"DELETE FROM ""CondicoesPagamentoParcelas"" WHERE ""CodCondicao"" = @CodCondicao", condicao, tx);

            foreach (var parcela in condicao.Parcelas)
                parcela.CodCondicao = condicao.CodCondicao;

            await db.ExecuteAsync(SqlInserirParcela, condicao.Parcelas, tx);

            await tx.CommitAsync();
        }

        public async Task DeleteCondicaoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (!await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""CondicoesPagamento"" WHERE ""CodCondicao"" = @id)", new { id }))
                throw new Exception("Condição não encontrada.");

            var emUso = await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Compras"" WHERE ""CodCondicaoPagamento"" = @id)
                    OR EXISTS (SELECT 1 FROM ""Pessoas"" WHERE ""Discriminator"" = 'Cliente' AND ""CodCondicaoPagamento"" = @id)
                    OR EXISTS (SELECT 1 FROM ""Fornecedores"" WHERE ""CodCondicaoPagamento"" = @id)", new { id });
            if (emUso)
                throw new Exception("Não é possível excluir uma condição usada em compras, clientes ou fornecedores. Desative o cadastro.");

            await db.OpenAsync();
            using var tx = await db.BeginTransactionAsync();

            await db.ExecuteAsync(@"DELETE FROM ""CondicoesPagamentoParcelas"" WHERE ""CodCondicao"" = @id", new { id }, tx);
            await db.ExecuteAsync(@"DELETE FROM ""CondicoesPagamento"" WHERE ""CodCondicao"" = @id", new { id }, tx);

            await tx.CommitAsync();
        }
    }
}
