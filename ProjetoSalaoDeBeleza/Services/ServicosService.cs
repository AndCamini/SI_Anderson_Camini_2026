using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class ServicosService
    {
        private readonly Conexao _conexao;

        public ServicosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Servicos>> GetServicosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Servicos, TiposServicos, Servicos>(@"
                SELECT s.*, t.*
                FROM ""Servicos"" s
                INNER JOIN ""TiposServicos"" t ON t.""CodTipoServico"" = s.""CodTipoServico""
                ORDER BY s.""Servico""",
                (servico, tipo) =>
                {
                    servico.oTipoServico = tipo;
                    return servico;
                },
                splitOn: "CodTipoServico");
            return lista.ToList();
        }

        public async Task AddServicoAsync(Servicos servico)
        {
            Normalizar(servico);
            Validar(servico);

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Servicos"" WHERE ""Servico"" = @Servico)", servico))
                throw new Exception("Já existe um serviço com esse nome.");

            servico.DataCadastro = DateTime.UtcNow;
            servico.DataUltimaAlteracao = DateTime.UtcNow;
            servico.UsuarioUltimaAlteracao = "sistema";

            servico.CodServico = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Servicos""
                    (""Servico"", ""Descricao"", ""CodTipoServico"", ""TempoMedio"", ""Preco"", ""ComissaoPercentual"",
                     ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@Servico, @Descricao, @CodTipoServico, @TempoMedio, @Preco, @ComissaoPercentual,
                     @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodServico""", servico);
        }

        public async Task UpdateServicoAsync(Servicos servico)
        {
            Normalizar(servico);
            Validar(servico);

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Servicos"" WHERE ""Servico"" = @Servico AND ""CodServico"" <> @CodServico)", servico))
                throw new Exception("Já existe um serviço com esse nome.");

            servico.DataUltimaAlteracao = DateTime.UtcNow;
            servico.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Servicos"" SET
                    ""Servico"" = @Servico,
                    ""Descricao"" = @Descricao,
                    ""CodTipoServico"" = @CodTipoServico,
                    ""TempoMedio"" = @TempoMedio,
                    ""Preco"" = @Preco,
                    ""ComissaoPercentual"" = @ComissaoPercentual,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodServico"" = @CodServico", servico);

            if (linhas == 0) throw new Exception("Serviço não encontrado.");
        }

        public async Task DeleteServicoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Agendamentos"" WHERE ""CodServico"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um serviço que possui agendamentos. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Servicos"" WHERE ""CodServico"" = @id", new { id });
            if (linhas == 0) throw new Exception("Serviço não encontrado.");
        }

        private static void Normalizar(Servicos servico)
        {
            servico.Servico = servico.Servico?.Trim().ToUpper() ?? string.Empty;
            servico.Descricao = Validacoes.Limpar(servico.Descricao);
        }

        private static void Validar(Servicos servico)
        {
            Validacoes.ValidarObrigatorio(servico.Servico, "Nome do serviço é obrigatório.");
            Validacoes.ValidarTamanho(servico.Servico, 100, "Nome do serviço");
            Validacoes.ValidarTamanho(servico.Descricao, 500, "Descrição");

            if (servico.CodTipoServico == 0)
                throw new Exception("Selecione o tipo de serviço.");

            if (servico.TempoMedio < 1 || servico.TempoMedio > 720)
                throw new Exception("Tempo médio deve ser entre 1 e 720 minutos.");

            if (servico.Preco <= 0)
                throw new Exception("Preço deve ser maior que zero.");

            if (servico.ComissaoPercentual < 0 || servico.ComissaoPercentual > 100)
                throw new Exception("Comissão deve ser entre 0% e 100%.");
        }
    }
}
