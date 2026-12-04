using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class FornecedoresService
    {
        private readonly Conexao _conexao;

        public FornecedoresService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Fornecedores>> GetFornecedoresAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Fornecedores, Cidades, Fornecedores>(@"
                SELECT f.*, c.*
                FROM ""Fornecedores"" f
                INNER JOIN ""Cidades"" c ON c.""CodCidade"" = f.""CodCidade""
                ORDER BY f.""CodFornecedor""",
                (fornecedor, cidade) =>
                {
                    fornecedor.oCidade = cidade;
                    return fornecedor;
                },
                splitOn: "CodCidade");
            return lista.ToList();
        }

        public async Task AddFornecedorAsync(Fornecedores fornecedor)
        {
            Normalizar(fornecedor);
            Validar(fornecedor);

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Fornecedores"" WHERE ""CNPJ"" = @CNPJ)", fornecedor))
                throw new Exception("Já existe um fornecedor com este CNPJ.");

            if (fornecedor.CodCidade == 0)
                throw new Exception("Selecione uma cidade.");

            fornecedor.DataCadastro = DateTime.UtcNow;
            fornecedor.DataUltimaAlteracao = DateTime.UtcNow;
            fornecedor.UsuarioUltimaAlteracao = "sistema";

            fornecedor.CodFornecedor = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Fornecedores""
                    (""RazaoSocial"", ""NomeFantasia"", ""CNPJ"", ""PessoaJuridica"", ""InscricaoEstadual"", ""Email"", ""Telefone"",
                     ""CEP"", ""Rua"", ""Numero"", ""Complemento"", ""Bairro"", ""CodCidade"", ""CodCondicaoPagamento"", ""Ativo"",
                     ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@RazaoSocial, @NomeFantasia, @CNPJ, @PessoaJuridica, @InscricaoEstadual, @Email, @Telefone,
                     @CEP, @Rua, @Numero, @Complemento, @Bairro, @CodCidade, @CodCondicaoPagamento, @Ativo,
                     @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodFornecedor""", fornecedor);
        }

        public async Task UpdateFornecedorAsync(Fornecedores fornecedor)
        {
            Normalizar(fornecedor);
            Validar(fornecedor);

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Fornecedores"" WHERE ""CNPJ"" = @CNPJ AND ""CodFornecedor"" <> @CodFornecedor)", fornecedor))
                throw new Exception("Já existe um fornecedor com este CNPJ.");

            if (fornecedor.CodCidade == 0)
                throw new Exception("Selecione uma cidade.");

            fornecedor.DataUltimaAlteracao = DateTime.UtcNow;
            fornecedor.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Fornecedores"" SET
                    ""RazaoSocial"" = @RazaoSocial,
                    ""NomeFantasia"" = @NomeFantasia,
                    ""CNPJ"" = @CNPJ,
                    ""InscricaoEstadual"" = @InscricaoEstadual,
                    ""Email"" = @Email,
                    ""Telefone"" = @Telefone,
                    ""CEP"" = @CEP,
                    ""Rua"" = @Rua,
                    ""Numero"" = @Numero,
                    ""Complemento"" = @Complemento,
                    ""Bairro"" = @Bairro,
                    ""CodCidade"" = @CodCidade,
                    ""CodCondicaoPagamento"" = @CodCondicaoPagamento,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodFornecedor"" = @CodFornecedor", fornecedor);

            if (linhas == 0) throw new Exception("Fornecedor não encontrado.");
        }

        public async Task DeleteFornecedorAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Compras"" WHERE ""CodFornecedor"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um fornecedor que possui compras lançadas. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Fornecedores"" WHERE ""CodFornecedor"" = @id", new { id });
            if (linhas == 0) throw new Exception("Fornecedor não encontrado.");
        }

        private static void Normalizar(Fornecedores fornecedor)
        {
            fornecedor.RazaoSocial = fornecedor.RazaoSocial?.ToUpper() ?? string.Empty;
            fornecedor.NomeFantasia = fornecedor.NomeFantasia?.ToUpper();
            fornecedor.CNPJ = fornecedor.CNPJ?.ToUpper() ?? string.Empty;
            fornecedor.InscricaoEstadual = fornecedor.InscricaoEstadual?.ToUpper();
            fornecedor.Rua = fornecedor.Rua?.ToUpper();
            fornecedor.Bairro = fornecedor.Bairro?.ToUpper();
            fornecedor.Complemento = fornecedor.Complemento?.ToUpper();
        }

        private static void Validar(Fornecedores fornecedor)
        {
            Validacoes.ValidarObrigatorio(fornecedor.RazaoSocial, "Razão social é obrigatória.");
            Validacoes.ValidarObrigatorio(fornecedor.CNPJ, "CNPJ é obrigatório.");
            Validacoes.ValidarCnpj(fornecedor.CNPJ);
            fornecedor.CNPJ = Validacoes.SomenteDigitos(fornecedor.CNPJ);

            fornecedor.Email = Validacoes.NormalizarEmail(fornecedor.Email);
            Validacoes.ValidarTelefoneOpcional(fornecedor.Telefone);
            fornecedor.CEP = Validacoes.NormalizarCep(fornecedor.CEP);

            if (string.IsNullOrWhiteSpace(fornecedor.InscricaoEstadual))
            {
                fornecedor.InscricaoEstadual = null;
                return;
            }

            var ie = fornecedor.InscricaoEstadual.Trim().ToUpper();
            if (ie == "ISENTO") return;

            var digitos = Validacoes.SomenteDigitos(ie);
            if (ie.Any(c => !char.IsDigit(c) && c != '.' && c != '-' && c != '/') || digitos.Length < 8 || digitos.Length > 14)
                throw new Exception("Inscrição estadual inválida. Informe de 8 a 14 números ou ISENTO.");
            fornecedor.InscricaoEstadual = digitos;
        }
    }
}
