using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class FuncionariosService
    {
        private readonly Conexao _conexao;

        public FuncionariosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Funcionarios>> GetFuncionariosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Funcionarios, Cidades, Cargos, Funcionarios>(@"
                SELECT p.*, c.*, g.*
                FROM ""Pessoas"" p
                INNER JOIN ""Cidades"" c ON c.""CodCidade"" = p.""CodCidade""
                LEFT JOIN ""Cargos"" g ON g.""CodCargo"" = p.""CodCargo""
                WHERE p.""Discriminator"" = 'Funcionario'
                ORDER BY p.""CodPessoa""",
                (funcionario, cidade, cargo) =>
                {
                    funcionario.oCidade = cidade;
                    funcionario.oCargo = cargo;
                    return funcionario;
                },
                splitOn: "CodCidade,CodCargo");
            return lista.ToList();
        }

        public async Task<Funcionarios?> GetFuncionarioByIdAsync(int id)
        {
            using var db = _conexao.Abrir();
            return await db.QueryFirstOrDefaultAsync<Funcionarios>(
                @"SELECT * FROM ""Pessoas"" WHERE ""CodPessoa"" = @id AND ""Discriminator"" = 'Funcionario'", new { id });
        }

        public async Task AddFuncionarioAsync(Funcionarios funcionario)
        {
            Normalizar(funcionario);
            Validar(funcionario);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, funcionario);

            funcionario.DataCadastro = DateTime.UtcNow;
            funcionario.DataUltimaAlteracao = DateTime.UtcNow;
            funcionario.UsuarioUltimaAlteracao = "sistema";

            funcionario.CodPessoa = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Pessoas""
                    (""Discriminator"", ""Nome"", ""CPF"", ""PessoaJuridica"", ""Email"", ""Telefone"", ""DataNascimento"",
                     ""CEP"", ""Logradouro"", ""Numero"", ""Complemento"", ""Bairro"", ""CodCidade"", ""Ativo"",
                     ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"",
                     ""CodCargo"", ""Salario"", ""DataAdmissao"", ""DataDemissao"", ""ComissaoPercentual"")
                VALUES
                    ('Funcionario', @Nome, @CPF, @PessoaJuridica, @Email, @Telefone, @DataNascimento,
                     @CEP, @Logradouro, @Numero, @Complemento, @Bairro, @CodCidade, @Ativo,
                     @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao,
                     @CodCargo, @Salario, @DataAdmissao, @DataDemissao, @ComissaoPercentual)
                RETURNING ""CodPessoa""", funcionario);
        }

        public async Task UpdateFuncionarioAsync(Funcionarios funcionario)
        {
            Normalizar(funcionario);
            Validar(funcionario);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, funcionario);

            funcionario.DataUltimaAlteracao = DateTime.UtcNow;
            funcionario.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Pessoas"" SET
                    ""Nome"" = @Nome,
                    ""CPF"" = @CPF,
                    ""Email"" = @Email,
                    ""Telefone"" = @Telefone,
                    ""DataNascimento"" = @DataNascimento,
                    ""CodCidade"" = @CodCidade,
                    ""CodCargo"" = @CodCargo,
                    ""Salario"" = @Salario,
                    ""DataAdmissao"" = @DataAdmissao,
                    ""DataDemissao"" = @DataDemissao,
                    ""ComissaoPercentual"" = @ComissaoPercentual,
                    ""Logradouro"" = @Logradouro,
                    ""Bairro"" = @Bairro,
                    ""Complemento"" = @Complemento,
                    ""Numero"" = @Numero,
                    ""CEP"" = @CEP,
                    ""Ativo"" = @Ativo,
                    ""PessoaJuridica"" = @PessoaJuridica,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodPessoa"" = @CodPessoa AND ""Discriminator"" = 'Funcionario'", funcionario);

            if (linhas == 0) throw new Exception("Funcionário não encontrado.");
        }

        public async Task DeleteFuncionarioAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Agendamentos"" WHERE ""CodFuncionario"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um funcionário que possui agendamentos. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(
                @"DELETE FROM ""Pessoas"" WHERE ""CodPessoa"" = @id AND ""Discriminator"" = 'Funcionario'", new { id });
            if (linhas == 0) throw new Exception("Funcionário não encontrado.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Funcionarios funcionario)
        {
            if (!string.IsNullOrWhiteSpace(funcionario.CPF) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Pessoas"" WHERE ""CPF"" = @CPF AND ""CodPessoa"" <> @CodPessoa)", funcionario))
                throw new Exception("Já existe uma pessoa cadastrada com este CPF/CNPJ.");

            if (!string.IsNullOrWhiteSpace(funcionario.Email) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Pessoas"" WHERE ""Email"" = @Email AND ""CodPessoa"" <> @CodPessoa)", funcionario))
                throw new Exception("Já existe uma pessoa cadastrada com este e-mail.");
        }

        private static void Normalizar(Funcionarios funcionario)
        {
            funcionario.Nome = funcionario.Nome?.ToUpper() ?? string.Empty;
            funcionario.CPF = funcionario.CPF?.ToUpper() ?? string.Empty;
            funcionario.Logradouro = funcionario.Logradouro?.ToUpper();
            funcionario.Bairro = funcionario.Bairro?.ToUpper();
            funcionario.Complemento = funcionario.Complemento?.ToUpper();
        }

        private static void Validar(Funcionarios funcionario)
        {
            Validacoes.ValidarPessoa(funcionario, true);

            if (funcionario.Salario < 0)
                throw new Exception("Salário não pode ser negativo.");

            if (funcionario.ComissaoPercentual < 0 || funcionario.ComissaoPercentual > 100)
                throw new Exception("Comissão deve ser entre 0% e 100%.");

            if (funcionario.DataAdmissao == default)
                throw new Exception("Informe a data de admissão.");

            if (funcionario.DataNascimento != default &&
                funcionario.DataAdmissao.Date < funcionario.DataNascimento.Date.AddYears(14))
                throw new Exception("O funcionário deve ter ao menos 14 anos na data de admissão.");

            if (funcionario.DataDemissao.HasValue && funcionario.DataDemissao.Value.Date < funcionario.DataAdmissao.Date)
                throw new Exception("Data de demissão não pode ser anterior à data de admissão.");
        }
    }
}
