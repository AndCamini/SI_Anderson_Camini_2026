using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class FormasPagamentoService
    {
        private readonly Conexao _conexao;

        public FormasPagamentoService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<FormasPagamento>> GetFormasPagamentoAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<FormasPagamento>(@"SELECT * FROM ""FormasPagamento"" ORDER BY ""CodFormaPagamento""");
            return lista.ToList();
        }

        public async Task AddFormaPagamentoAsync(FormasPagamento forma)
        {
            forma.FormaPagamento = forma.FormaPagamento?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(forma.FormaPagamento, "Descrição da forma de pagamento é obrigatória.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""FormasPagamento"" WHERE ""FormaPagamento"" = @FormaPagamento)", forma))
                throw new Exception("Já existe uma forma de pagamento com essa descrição.");

            forma.DataCadastro = DateTime.UtcNow;
            forma.DataUltimaAlteracao = DateTime.UtcNow;
            forma.UsuarioUltimaAlteracao = "sistema";

            forma.CodFormaPagamento = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""FormasPagamento"" (""FormaPagamento"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@FormaPagamento, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodFormaPagamento""", forma);
        }

        public async Task UpdateFormaPagamentoAsync(FormasPagamento forma)
        {
            forma.FormaPagamento = forma.FormaPagamento?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(forma.FormaPagamento, "Descrição da forma de pagamento é obrigatória.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""FormasPagamento"" WHERE ""FormaPagamento"" = @FormaPagamento AND ""CodFormaPagamento"" <> @CodFormaPagamento)", forma))
                throw new Exception("Já existe uma forma de pagamento com essa descrição.");

            forma.DataUltimaAlteracao = DateTime.UtcNow;
            forma.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""FormasPagamento"" SET
                    ""FormaPagamento"" = @FormaPagamento,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodFormaPagamento"" = @CodFormaPagamento", forma);

            if (linhas == 0) throw new Exception("Forma de pagamento não encontrada.");
        }

        public async Task DeleteFormaPagamentoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Compras"" WHERE ""CodFormaPagamento"" = @id)", new { id }))
                throw new Exception("Não é possível excluir uma forma de pagamento usada em compras. Desative o cadastro.");

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""CondicoesPagamento"" WHERE ""CodFormaPagamento"" = @id)", new { id }))
                throw new Exception("Não é possível excluir uma forma de pagamento definida como padrão de uma condição.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""FormasPagamento"" WHERE ""CodFormaPagamento"" = @id", new { id });
            if (linhas == 0) throw new Exception("Forma de pagamento não encontrada.");
        }
    }
}
