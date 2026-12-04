using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class PaisesService
    {
        private readonly Conexao _conexao;

        public PaisesService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Paises>> GetPaisesAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Paises>(@"SELECT * FROM ""Paises"" ORDER BY ""CodPais""");
            return lista.ToList();
        }

        public async Task<Paises?> GetPaisByIdAsync(int id)
        {
            using var db = _conexao.Abrir();
            return await db.QueryFirstOrDefaultAsync<Paises>(
                @"SELECT * FROM ""Paises"" WHERE ""CodPais"" = @id", new { id });
        }

        public async Task AddPaisAsync(Paises pais)
        {
            Normalizar(pais);
            Validar(pais);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, pais);

            pais.DataCadastro = DateTime.UtcNow;
            pais.DataUltimaAlteracao = DateTime.UtcNow;
            pais.UsuarioUltimaAlteracao = "sistema";

            pais.CodPais = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Paises"" (""Pais"", ""Sigla"", ""DDI"", ""Moeda"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@Pais, @Sigla, @DDI, @Moeda, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodPais""", pais);
        }

        public async Task UpdatePaisAsync(Paises pais)
        {
            Normalizar(pais);
            Validar(pais);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, pais);

            pais.DataUltimaAlteracao = DateTime.UtcNow;
            pais.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Paises"" SET
                    ""Pais"" = @Pais,
                    ""Sigla"" = @Sigla,
                    ""DDI"" = @DDI,
                    ""Moeda"" = @Moeda,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodPais"" = @CodPais", pais);

            if (linhas == 0) throw new Exception("País não encontrado.");
        }

        public async Task DeletePaisAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Estados"" WHERE ""CodPais"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um país que possui estados vinculados.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Paises"" WHERE ""CodPais"" = @id", new { id });
            if (linhas == 0) throw new Exception("País não encontrado.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Paises pais)
        {
            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Paises"" WHERE ""Pais"" = @Pais AND ""CodPais"" <> @CodPais)", pais))
                throw new Exception("Já existe um país com esse nome.");

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Paises"" WHERE ""Sigla"" = @Sigla AND ""CodPais"" <> @CodPais)", pais))
                throw new Exception("Já existe um país com essa sigla.");
        }

        private static void Normalizar(Paises pais)
        {
            pais.Pais = pais.Pais?.ToUpper() ?? string.Empty;
            pais.Sigla = pais.Sigla?.ToUpper() ?? string.Empty;
            pais.DDI = pais.DDI?.ToUpper() ?? string.Empty;
            pais.Moeda = pais.Moeda?.ToUpper() ?? string.Empty;
        }

        private static void Validar(Paises pais)
        {
            Validacoes.ValidarObrigatorio(pais.Pais, "Nome do país é obrigatório.");

            if (pais.Sigla.Length < 2 || pais.Sigla.Length > 3 || !pais.Sigla.All(char.IsLetter))
                throw new Exception("Sigla deve ter 2 ou 3 letras.");

            var ddi = pais.DDI.Trim().TrimStart('+');
            if (ddi.Length < 1 || ddi.Length > 4 || !ddi.All(char.IsDigit))
                throw new Exception("DDI inválido. Informe de 1 a 4 números (ex: 55).");

            Validacoes.ValidarObrigatorio(pais.Moeda, "Moeda é obrigatória.");
        }
    }
}
