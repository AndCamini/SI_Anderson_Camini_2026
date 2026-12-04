using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class TiposVeiculoService
    {
        private readonly Conexao _conexao;

        public TiposVeiculoService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<TiposVeiculos>> GetTiposAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<TiposVeiculos>(@"SELECT * FROM ""TiposVeiculos"" ORDER BY ""CodTipo""");
            return lista.ToList();
        }

        public async Task AddTipoAsync(TiposVeiculos tipo)
        {
            tipo.Tipo = tipo.Tipo?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(tipo.Tipo, "Descrição do tipo é obrigatória.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""TiposVeiculos"" WHERE ""Tipo"" = @Tipo)", tipo))
                throw new Exception("Já existe um tipo com esse nome.");

            tipo.DataCadastro = DateTime.UtcNow;
            tipo.DataUltimaAlteracao = DateTime.UtcNow;
            tipo.UsuarioUltimaAlteracao = "sistema";

            tipo.CodTipo = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""TiposVeiculos"" (""Tipo"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@Tipo, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodTipo""", tipo);
        }

        public async Task UpdateTipoAsync(TiposVeiculos tipo)
        {
            tipo.Tipo = tipo.Tipo?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(tipo.Tipo, "Descrição do tipo é obrigatória.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""TiposVeiculos"" WHERE ""Tipo"" = @Tipo AND ""CodTipo"" <> @CodTipo)", tipo))
                throw new Exception("Já existe um tipo com esse nome.");

            tipo.DataUltimaAlteracao = DateTime.UtcNow;
            tipo.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""TiposVeiculos"" SET
                    ""Tipo"" = @Tipo,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodTipo"" = @CodTipo", tipo);

            if (linhas == 0) throw new Exception("Tipo não encontrado.");
        }

        public async Task DeleteTipoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Veiculos"" WHERE ""CodTipo"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um tipo que possui veículos vinculados.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""TiposVeiculos"" WHERE ""CodTipo"" = @id", new { id });
            if (linhas == 0) throw new Exception("Tipo não encontrado.");
        }
    }
}
