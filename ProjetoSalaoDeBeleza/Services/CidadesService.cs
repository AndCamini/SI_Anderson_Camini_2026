using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class CidadesService
    {
        private readonly Conexao _conexao;

        public CidadesService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Cidades>> GetCidadesAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Cidades, Estados, Cidades>(@"
                SELECT c.*, e.*
                FROM ""Cidades"" c
                INNER JOIN ""Estados"" e ON e.""CodEstado"" = c.""CodEstado""
                ORDER BY c.""CodCidade""",
                (cidade, estado) =>
                {
                    cidade.oEstado = estado;
                    return cidade;
                },
                splitOn: "CodEstado");
            return lista.ToList();
        }

        public async Task<Cidades?> GetCidadeByIdAsync(int id)
        {
            using var db = _conexao.Abrir();
            return await db.QueryFirstOrDefaultAsync<Cidades>(
                @"SELECT * FROM ""Cidades"" WHERE ""CodCidade"" = @id", new { id });
        }

        public async Task AddCidadeAsync(Cidades cidade)
        {
            cidade.Cidade = cidade.Cidade?.ToUpper() ?? string.Empty;
            Validar(cidade);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, cidade);

            cidade.DataCadastro = DateTime.UtcNow;
            cidade.DataUltimaAlteracao = DateTime.UtcNow;
            cidade.UsuarioUltimaAlteracao = "sistema";

            cidade.CodCidade = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Cidades"" (""Cidade"", ""DDD"", ""CodEstado"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@Cidade, @DDD, @CodEstado, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodCidade""", cidade);
        }

        public async Task UpdateCidadeAsync(Cidades cidade)
        {
            cidade.Cidade = cidade.Cidade?.ToUpper() ?? string.Empty;
            Validar(cidade);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, cidade);

            cidade.DataUltimaAlteracao = DateTime.UtcNow;
            cidade.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Cidades"" SET
                    ""Cidade"" = @Cidade,
                    ""DDD"" = @DDD,
                    ""CodEstado"" = @CodEstado,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodCidade"" = @CodCidade", cidade);

            if (linhas == 0) throw new Exception("Cidade não encontrada.");
        }

        public async Task DeleteCidadeAsync(int id)
        {
            using var db = _conexao.Abrir();

            var emUso = await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Pessoas"" WHERE ""CodCidade"" = @id)
                    OR EXISTS (SELECT 1 FROM ""Fornecedores"" WHERE ""CodCidade"" = @id)
                    OR EXISTS (SELECT 1 FROM ""Transportadores"" WHERE ""CodCidade"" = @id)", new { id });
            if (emUso)
                throw new Exception("Não é possível excluir uma cidade vinculada a clientes, funcionários, fornecedores ou transportadores.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Cidades"" WHERE ""CodCidade"" = @id", new { id });
            if (linhas == 0) throw new Exception("Cidade não encontrada.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Cidades cidade)
        {
            if (await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Cidades""
                               WHERE ""Cidade"" = @Cidade AND ""CodEstado"" = @CodEstado AND ""CodCidade"" <> @CodCidade)", cidade))
                throw new Exception("Já existe uma cidade com esse nome neste estado.");
        }

        private static void Validar(Cidades cidade)
        {
            Validacoes.ValidarObrigatorio(cidade.Cidade, "Nome da cidade é obrigatório.");

            if (cidade.CodEstado == 0)
                throw new Exception("Selecione um estado.");

            if (cidade.DDD.HasValue && (cidade.DDD < 11 || cidade.DDD > 99))
                throw new Exception("DDD inválido. Informe um valor entre 11 e 99.");
        }
    }
}
