using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class MarcasVeiculosService
    {
        private readonly Conexao _conexao;

        public MarcasVeiculosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<MarcasVeiculos>> GetMarcasAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<MarcasVeiculos>(@"SELECT * FROM ""MarcasVeiculos"" ORDER BY ""CodMarca""");
            return lista.ToList();
        }

        public async Task AddMarcaAsync(MarcasVeiculos marca)
        {
            marca.MarcaVeiculo = marca.MarcaVeiculo?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(marca.MarcaVeiculo, "Nome da marca é obrigatório.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""MarcasVeiculos"" WHERE ""MarcaVeiculo"" = @MarcaVeiculo)", marca))
                throw new Exception("Já existe uma marca com esse nome.");

            marca.DataCadastro = DateTime.UtcNow;
            marca.DataUltimaAlteracao = DateTime.UtcNow;
            marca.UsuarioUltimaAlteracao = "sistema";

            marca.CodMarca = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""MarcasVeiculos"" (""MarcaVeiculo"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@MarcaVeiculo, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodMarca""", marca);
        }

        public async Task UpdateMarcaAsync(MarcasVeiculos marca)
        {
            marca.MarcaVeiculo = marca.MarcaVeiculo?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(marca.MarcaVeiculo, "Nome da marca é obrigatório.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""MarcasVeiculos"" WHERE ""MarcaVeiculo"" = @MarcaVeiculo AND ""CodMarca"" <> @CodMarca)", marca))
                throw new Exception("Já existe uma marca com esse nome.");

            marca.DataUltimaAlteracao = DateTime.UtcNow;
            marca.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""MarcasVeiculos"" SET
                    ""MarcaVeiculo"" = @MarcaVeiculo,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodMarca"" = @CodMarca", marca);

            if (linhas == 0) throw new Exception("Marca não encontrada.");
        }

        public async Task DeleteMarcaAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Veiculos"" WHERE ""CodMarca"" = @id)", new { id }))
                throw new Exception("Não é possível excluir uma marca que possui veículos vinculados.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""MarcasVeiculos"" WHERE ""CodMarca"" = @id", new { id });
            if (linhas == 0) throw new Exception("Marca não encontrada.");
        }
    }
}
