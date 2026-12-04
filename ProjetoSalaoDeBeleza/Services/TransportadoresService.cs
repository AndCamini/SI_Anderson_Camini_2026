using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class TransportadoresService
    {
        private readonly Conexao _conexao;

        public TransportadoresService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Transportadores>> GetTransportadoresAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Transportadores, Cidades, Transportadores>(@"
                SELECT t.*, c.*
                FROM ""Transportadores"" t
                INNER JOIN ""Cidades"" c ON c.""CodCidade"" = t.""CodCidade""
                ORDER BY t.""CodTransportador""",
                (transportador, cidade) =>
                {
                    transportador.oCidade = cidade;
                    return transportador;
                },
                splitOn: "CodCidade");
            return lista.ToList();
        }

        public async Task AddTransportadorAsync(Transportadores transportador)
        {
            Normalizar(transportador);
            Validar(transportador);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, transportador);

            transportador.DataCadastro = DateTime.UtcNow;
            transportador.DataUltimaAlteracao = DateTime.UtcNow;
            transportador.UsuarioUltimaAlteracao = "sistema";

            transportador.CodTransportador = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Transportadores""
                    (""Nome"", ""CPF"", ""CNPJ"", ""Email"", ""Telefone"", ""CEP"", ""Rua"", ""Numero"", ""Complemento"", ""Bairro"",
                     ""CodCidade"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@Nome, @CPF, @CNPJ, @Email, @Telefone, @CEP, @Rua, @Numero, @Complemento, @Bairro,
                     @CodCidade, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodTransportador""", transportador);
        }

        public async Task UpdateTransportadorAsync(Transportadores transportador)
        {
            Normalizar(transportador);
            Validar(transportador);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, transportador);

            transportador.DataUltimaAlteracao = DateTime.UtcNow;
            transportador.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Transportadores"" SET
                    ""Nome"" = @Nome,
                    ""CPF"" = @CPF,
                    ""CNPJ"" = @CNPJ,
                    ""Email"" = @Email,
                    ""Telefone"" = @Telefone,
                    ""CEP"" = @CEP,
                    ""Rua"" = @Rua,
                    ""Numero"" = @Numero,
                    ""Complemento"" = @Complemento,
                    ""Bairro"" = @Bairro,
                    ""CodCidade"" = @CodCidade,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodTransportador"" = @CodTransportador", transportador);

            if (linhas == 0) throw new Exception("Transportador não encontrado.");
        }

        public async Task DeleteTransportadorAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Veiculos"" WHERE ""CodTransportador"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um transportador que possui veículos vinculados.");

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Compras"" WHERE ""CodTransportador"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um transportador vinculado a compras. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Transportadores"" WHERE ""CodTransportador"" = @id", new { id });
            if (linhas == 0) throw new Exception("Transportador não encontrado.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Transportadores transportador)
        {
            if (string.IsNullOrWhiteSpace(transportador.CPF) && string.IsNullOrWhiteSpace(transportador.CNPJ))
                throw new Exception("Informe CPF ou CNPJ.");

            if (!string.IsNullOrWhiteSpace(transportador.CPF) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Transportadores"" WHERE ""CPF"" = @CPF AND ""CodTransportador"" <> @CodTransportador)", transportador))
                throw new Exception("Já existe um transportador com este CPF.");

            if (!string.IsNullOrWhiteSpace(transportador.CNPJ) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Transportadores"" WHERE ""CNPJ"" = @CNPJ AND ""CodTransportador"" <> @CodTransportador)", transportador))
                throw new Exception("Já existe um transportador com este CNPJ.");

            if (!string.IsNullOrWhiteSpace(transportador.Email) &&
                await db.ExecuteScalarAsync<bool>(@"
                    SELECT EXISTS (SELECT 1 FROM ""Transportadores"" WHERE ""Email"" = @Email AND ""CodTransportador"" <> @CodTransportador)", transportador))
                throw new Exception("Já existe um transportador com este e-mail.");

            if (transportador.CodCidade == 0)
                throw new Exception("Selecione uma cidade.");
        }

        private static void Normalizar(Transportadores transportador)
        {
            transportador.Nome = transportador.Nome?.ToUpper() ?? string.Empty;
            transportador.CPF = transportador.CPF?.ToUpper();
            transportador.CNPJ = transportador.CNPJ?.ToUpper();
            transportador.Rua = transportador.Rua?.ToUpper();
            transportador.Bairro = transportador.Bairro?.ToUpper();
            transportador.Complemento = transportador.Complemento?.ToUpper();
        }

        private static void Validar(Transportadores transportador)
        {
            Validacoes.ValidarObrigatorio(transportador.Nome, "Nome é obrigatório.");
            transportador.CPF = Validacoes.NormalizarCpfOpcional(transportador.CPF);
            transportador.CNPJ = Validacoes.NormalizarCnpjOpcional(transportador.CNPJ);
            transportador.Email = Validacoes.NormalizarEmail(transportador.Email);
            Validacoes.ValidarTelefoneOpcional(transportador.Telefone);
            transportador.CEP = Validacoes.NormalizarCep(transportador.CEP);
        }
    }
}
