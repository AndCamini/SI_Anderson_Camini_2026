using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class EstadosService
    {
        private readonly Conexao _conexao;

        public EstadosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Estados>> GetEstadosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Estados, Paises, Estados>(@"
                SELECT e.*, p.*
                FROM ""Estados"" e
                INNER JOIN ""Paises"" p ON p.""CodPais"" = e.""CodPais""
                ORDER BY e.""CodEstado""",
                (estado, pais) =>
                {
                    estado.oPais = pais;
                    return estado;
                },
                splitOn: "CodPais");
            return lista.ToList();
        }

        public async Task<Estados?> GetEstadoByIdAsync(int id)
        {
            using var db = _conexao.Abrir();
            return await db.QueryFirstOrDefaultAsync<Estados>(
                @"SELECT * FROM ""Estados"" WHERE ""CodEstado"" = @id", new { id });
        }

        public async Task AddEstadoAsync(Estados estado)
        {
            Normalizar(estado);
            Validar(estado);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, estado);

            estado.DataCadastro = DateTime.UtcNow;
            estado.DataUltimaAlteracao = DateTime.UtcNow;
            estado.UsuarioUltimaAlteracao = "sistema";

            estado.CodEstado = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Estados"" (""Estado"", ""UF"", ""CodPais"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@Estado, @UF, @CodPais, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodEstado""", estado);
        }

        public async Task UpdateEstadoAsync(Estados estado)
        {
            Normalizar(estado);
            Validar(estado);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, estado);

            estado.DataUltimaAlteracao = DateTime.UtcNow;
            estado.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Estados"" SET
                    ""Estado"" = @Estado,
                    ""UF"" = @UF,
                    ""CodPais"" = @CodPais,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodEstado"" = @CodEstado", estado);

            if (linhas == 0) throw new Exception("Estado não encontrado.");
        }

        public async Task DeleteEstadoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Cidades"" WHERE ""CodEstado"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um estado que possui cidades vinculadas.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Estados"" WHERE ""CodEstado"" = @id", new { id });
            if (linhas == 0) throw new Exception("Estado não encontrado.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Estados estado)
        {
            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Estados"" WHERE ""Estado"" = @Estado AND ""CodEstado"" <> @CodEstado)", estado))
                throw new Exception("Já existe um estado com esse nome.");

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Estados"" WHERE ""UF"" = @UF AND ""CodPais"" = @CodPais AND ""CodEstado"" <> @CodEstado)", estado))
                throw new Exception("Já existe um estado com essa UF neste país.");
        }

        private static void Normalizar(Estados estado)
        {
            estado.Estado = estado.Estado?.ToUpper() ?? string.Empty;
            estado.UF = estado.UF?.ToUpper() ?? string.Empty;
        }

        private static void Validar(Estados estado)
        {
            Validacoes.ValidarObrigatorio(estado.Estado, "Nome do estado é obrigatório.");

            if (estado.UF.Length < 2 || estado.UF.Length > 3 || !estado.UF.All(char.IsLetter))
                throw new Exception("UF deve ter 2 ou 3 letras.");

            if (estado.CodPais == 0)
                throw new Exception("Selecione um país.");
        }
    }
}
