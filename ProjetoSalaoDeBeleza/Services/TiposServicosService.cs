using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class TiposServicosService
    {
        private readonly Conexao _conexao;

        public TiposServicosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<TiposServicos>> GetTiposServicosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<TiposServicos>(@"SELECT * FROM ""TiposServicos"" ORDER BY ""TipoServico""");
            return lista.ToList();
        }

        public async Task AddTipoServicoAsync(TiposServicos tipo)
        {
            tipo.TipoServico = tipo.TipoServico?.Trim().ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(tipo.TipoServico, "Descrição do tipo é obrigatória.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""TiposServicos"" WHERE ""TipoServico"" = @TipoServico)", tipo))
                throw new Exception("Já existe um tipo de serviço com essa descrição.");

            tipo.DataCadastro = DateTime.UtcNow;
            tipo.DataUltimaAlteracao = DateTime.UtcNow;
            tipo.UsuarioUltimaAlteracao = "sistema";

            tipo.CodTipoServico = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""TiposServicos"" (""TipoServico"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@TipoServico, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodTipoServico""", tipo);
        }

        public async Task UpdateTipoServicoAsync(TiposServicos tipo)
        {
            tipo.TipoServico = tipo.TipoServico?.Trim().ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(tipo.TipoServico, "Descrição do tipo é obrigatória.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""TiposServicos"" WHERE ""TipoServico"" = @TipoServico AND ""CodTipoServico"" <> @CodTipoServico)", tipo))
                throw new Exception("Já existe um tipo de serviço com essa descrição.");

            tipo.DataUltimaAlteracao = DateTime.UtcNow;
            tipo.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""TiposServicos"" SET
                    ""TipoServico"" = @TipoServico,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodTipoServico"" = @CodTipoServico", tipo);

            if (linhas == 0) throw new Exception("Tipo de serviço não encontrado.");
        }

        public async Task DeleteTipoServicoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Servicos"" WHERE ""CodTipoServico"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um tipo que possui serviços vinculados.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""TiposServicos"" WHERE ""CodTipoServico"" = @id", new { id });
            if (linhas == 0) throw new Exception("Tipo de serviço não encontrado.");
        }
    }
}
