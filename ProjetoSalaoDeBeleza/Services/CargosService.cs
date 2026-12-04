using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class CargosService
    {
        private readonly Conexao _conexao;

        public CargosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Cargos>> GetCargosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Cargos>(@"SELECT * FROM ""Cargos"" ORDER BY ""Cargo""");
            return lista.ToList();
        }

        public async Task AddCargoAsync(Cargos cargo)
        {
            cargo.Cargo = cargo.Cargo?.Trim().ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(cargo.Cargo, "Descrição do cargo é obrigatória.");
            Validacoes.ValidarTamanho(cargo.Cargo, 50, "Descrição do cargo");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Cargos"" WHERE ""Cargo"" = @Cargo)", cargo))
                throw new Exception("Já existe um cargo com essa descrição.");

            cargo.DataCadastro = DateTime.UtcNow;
            cargo.DataUltimaAlteracao = DateTime.UtcNow;
            cargo.UsuarioUltimaAlteracao = "sistema";

            cargo.CodCargo = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Cargos"" (""Cargo"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@Cargo, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodCargo""", cargo);
        }

        public async Task UpdateCargoAsync(Cargos cargo)
        {
            cargo.Cargo = cargo.Cargo?.Trim().ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(cargo.Cargo, "Descrição do cargo é obrigatória.");
            Validacoes.ValidarTamanho(cargo.Cargo, 50, "Descrição do cargo");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Cargos"" WHERE ""Cargo"" = @Cargo AND ""CodCargo"" <> @CodCargo)", cargo))
                throw new Exception("Já existe um cargo com essa descrição.");

            cargo.DataUltimaAlteracao = DateTime.UtcNow;
            cargo.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Cargos"" SET
                    ""Cargo"" = @Cargo,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodCargo"" = @CodCargo", cargo);

            if (linhas == 0) throw new Exception("Cargo não encontrado.");
        }

        public async Task DeleteCargoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Pessoas"" WHERE ""Discriminator"" = 'Funcionario' AND ""CodCargo"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um cargo vinculado a funcionários. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Cargos"" WHERE ""CodCargo"" = @id", new { id });
            if (linhas == 0) throw new Exception("Cargo não encontrado.");
        }
    }
}
