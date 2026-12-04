using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class ClientesService
    {
        private readonly Conexao _conexao;

        private const string SqlSelect = @"
            SELECT p.*, c.*
            FROM ""Pessoas"" p
            INNER JOIN ""Cidades"" c ON c.""CodCidade"" = p.""CodCidade""
            WHERE p.""Discriminator"" = 'Cliente'";

        public ClientesService(Conexao conexao)
        {
            _conexao = conexao;
        }

        private static Clientes Montar(Clientes cliente, Cidades cidade)
        {
            cliente.oCidade = cidade;
            return cliente;
        }

        public async Task<List<Clientes>> GetClientesAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Clientes, Cidades, Clientes>(
                SqlSelect + @" ORDER BY p.""CodPessoa""", Montar, splitOn: "CodCidade");
            return lista.ToList();
        }

        public async Task<Clientes?> GetClienteByIdAsync(int id)
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Clientes, Cidades, Clientes>(
                SqlSelect + @" AND p.""CodPessoa"" = @id", Montar, new { id }, splitOn: "CodCidade");
            return lista.FirstOrDefault();
        }

        public async Task AddClienteAsync(Clientes cliente)
        {
            Normalizar(cliente);
            Validacoes.ValidarPessoa(cliente, false);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, cliente);

            cliente.DataCadastro = DateTime.UtcNow;
            cliente.DataUltimaAlteracao = DateTime.UtcNow;
            cliente.UsuarioUltimaAlteracao = "sistema";

            cliente.CodPessoa = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Pessoas""
                    (""Discriminator"", ""Nome"", ""CPF"", ""PessoaJuridica"", ""Email"", ""Telefone"", ""DataNascimento"",
                     ""CEP"", ""Logradouro"", ""Numero"", ""Complemento"", ""Bairro"", ""CodCidade"", ""Ativo"",
                     ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"",
                     ""TotalVisitas"", ""TotalGasto"", ""Observacoes"", ""UltimaVisita"", ""RecebeNotificacoes"", ""CodCondicaoPagamento"")
                VALUES
                    ('Cliente', @Nome, @CPF, @PessoaJuridica, @Email, @Telefone, @DataNascimento,
                     @CEP, @Logradouro, @Numero, @Complemento, @Bairro, @CodCidade, @Ativo,
                     @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao,
                     @TotalVisitas, @TotalGasto, @Observacoes, @UltimaVisita, @RecebeNotificacoes, @CodCondicaoPagamento)
                RETURNING ""CodPessoa""", cliente);
        }

        public async Task UpdateClienteAsync(Clientes cliente)
        {
            Normalizar(cliente);
            Validacoes.ValidarPessoa(cliente, false);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, cliente);

            cliente.DataUltimaAlteracao = DateTime.UtcNow;
            cliente.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Pessoas"" SET
                    ""Nome"" = @Nome,
                    ""CPF"" = @CPF,
                    ""Email"" = @Email,
                    ""Telefone"" = @Telefone,
                    ""DataNascimento"" = @DataNascimento,
                    ""CodCidade"" = @CodCidade,
                    ""Logradouro"" = @Logradouro,
                    ""Bairro"" = @Bairro,
                    ""Complemento"" = @Complemento,
                    ""Numero"" = @Numero,
                    ""CEP"" = @CEP,
                    ""Observacoes"" = @Observacoes,
                    ""RecebeNotificacoes"" = @RecebeNotificacoes,
                    ""Ativo"" = @Ativo,
                    ""PessoaJuridica"" = @PessoaJuridica,
                    ""CodCondicaoPagamento"" = @CodCondicaoPagamento,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodPessoa"" = @CodPessoa AND ""Discriminator"" = 'Cliente'", cliente);

            if (linhas == 0) throw new Exception("Cliente não encontrado.");
        }

        public async Task DeleteClienteAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Agendamentos"" WHERE ""CodCliente"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um cliente que possui agendamentos. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(
                @"DELETE FROM ""Pessoas"" WHERE ""CodPessoa"" = @id AND ""Discriminator"" = 'Cliente'", new { id });
            if (linhas == 0) throw new Exception("Cliente não encontrado.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Clientes cliente)
        {
            if (!string.IsNullOrWhiteSpace(cliente.CPF) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Pessoas""
                                   WHERE ""Discriminator"" = 'Cliente' AND ""CPF"" = @CPF AND ""CodPessoa"" <> @CodPessoa)", cliente))
                throw new Exception("Já existe um cliente com este CPF/CNPJ.");

            if (!string.IsNullOrWhiteSpace(cliente.Email) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Pessoas""
                                   WHERE ""Discriminator"" = 'Cliente' AND ""Email"" = @Email AND ""CodPessoa"" <> @CodPessoa)", cliente))
                throw new Exception("Já existe um cliente com este e-mail.");
        }

        private static void Normalizar(Clientes cliente)
        {
            cliente.Nome = cliente.Nome?.ToUpper() ?? string.Empty;
            cliente.CPF = cliente.CPF?.ToUpper() ?? string.Empty;
            cliente.Logradouro = cliente.Logradouro?.ToUpper();
            cliente.Bairro = cliente.Bairro?.ToUpper();
            cliente.Complemento = cliente.Complemento?.ToUpper();
        }
    }
}
