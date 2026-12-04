using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class VeiculosService
    {
        private readonly Conexao _conexao;

        public VeiculosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Veiculos>> GetVeiculosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Veiculos, MarcasVeiculos, TiposVeiculos, Transportadores, Veiculos>(@"
                SELECT v.*, m.*, t.*, tr.*
                FROM ""Veiculos"" v
                INNER JOIN ""MarcasVeiculos"" m ON m.""CodMarca"" = v.""CodMarca""
                INNER JOIN ""TiposVeiculos"" t ON t.""CodTipo"" = v.""CodTipo""
                INNER JOIN ""Transportadores"" tr ON tr.""CodTransportador"" = v.""CodTransportador""
                ORDER BY v.""CodVeiculo""",
                (veiculo, marca, tipo, transportador) =>
                {
                    veiculo.oMarca = marca;
                    veiculo.oTipo = tipo;
                    veiculo.oTransportador = transportador;
                    return veiculo;
                },
                splitOn: "CodMarca,CodTipo,CodTransportador");
            return lista.ToList();
        }

        public async Task AddVeiculoAsync(Veiculos veiculo)
        {
            Normalizar(veiculo);
            Validar(veiculo);

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Veiculos"" WHERE ""Placa"" = @Placa)", veiculo))
                throw new Exception("Já existe um veículo com esta placa.");

            veiculo.DataCadastro = DateTime.UtcNow;
            veiculo.DataUltimaAlteracao = DateTime.UtcNow;
            veiculo.UsuarioUltimaAlteracao = "sistema";

            veiculo.CodVeiculo = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Veiculos""
                    (""Placa"", ""PlacaMercosul"", ""Modelo"", ""Cor"", ""Ano"", ""CodMarca"", ""CodTipo"", ""CodTransportador"",
                     ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@Placa, @PlacaMercosul, @Modelo, @Cor, @Ano, @CodMarca, @CodTipo, @CodTransportador,
                     @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodVeiculo""", veiculo);
        }

        public async Task UpdateVeiculoAsync(Veiculos veiculo)
        {
            Normalizar(veiculo);
            Validar(veiculo);

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Veiculos"" WHERE ""Placa"" = @Placa AND ""CodVeiculo"" <> @CodVeiculo)", veiculo))
                throw new Exception("Já existe um veículo com esta placa.");

            veiculo.DataUltimaAlteracao = DateTime.UtcNow;
            veiculo.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Veiculos"" SET
                    ""Placa"" = @Placa,
                    ""PlacaMercosul"" = @PlacaMercosul,
                    ""Modelo"" = @Modelo,
                    ""Cor"" = @Cor,
                    ""Ano"" = @Ano,
                    ""CodMarca"" = @CodMarca,
                    ""CodTipo"" = @CodTipo,
                    ""CodTransportador"" = @CodTransportador,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodVeiculo"" = @CodVeiculo", veiculo);

            if (linhas == 0) throw new Exception("Veículo não encontrado.");
        }

        public async Task DeleteVeiculoAsync(int id)
        {
            using var db = _conexao.Abrir();
            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Veiculos"" WHERE ""CodVeiculo"" = @id", new { id });
            if (linhas == 0) throw new Exception("Veículo não encontrado.");
        }

        private static void Normalizar(Veiculos veiculo)
        {
            veiculo.Placa = (veiculo.Placa ?? string.Empty).Replace("-", "").Replace(" ", "").ToUpper();
            veiculo.Modelo = veiculo.Modelo?.ToUpper() ?? string.Empty;
            veiculo.Cor = veiculo.Cor?.ToUpper();
        }

        private static void Validar(Veiculos veiculo)
        {
            if (string.IsNullOrWhiteSpace(veiculo.Placa))
                throw new Exception("Placa é obrigatória.");

            var placa = veiculo.Placa.ToUpper().Trim();

            if (veiculo.PlacaMercosul)
            {
                if (placa.Length != 7)
                    throw new Exception("Placa Mercosul deve ter exatamente 7 caracteres (ex: ABC1D23).");

                bool formatoValido =
                    char.IsLetter(placa[0]) &&
                    char.IsLetter(placa[1]) &&
                    char.IsLetter(placa[2]) &&
                    char.IsDigit(placa[3]) &&
                    char.IsLetter(placa[4]) &&
                    char.IsDigit(placa[5]) &&
                    char.IsDigit(placa[6]);

                if (!formatoValido)
                    throw new Exception("Formato de placa Mercosul inválido. Use o formato ABC1D23 (3 letras, 1 número, 1 letra, 2 números).");
            }
            else
            {
                if (placa.Length != 7)
                    throw new Exception("Placa deve ter exatamente 7 caracteres (ex: ABC1234).");

                bool formatoValido =
                    char.IsLetter(placa[0]) &&
                    char.IsLetter(placa[1]) &&
                    char.IsLetter(placa[2]) &&
                    char.IsDigit(placa[3]) &&
                    char.IsDigit(placa[4]) &&
                    char.IsDigit(placa[5]) &&
                    char.IsDigit(placa[6]);

                if (!formatoValido)
                    throw new Exception("Formato de placa inválido. Use o formato ABC1234 (3 letras e 4 números).");
            }

            Validacoes.ValidarObrigatorio(veiculo.Modelo, "Modelo é obrigatório.");
            if (veiculo.CodMarca == 0) throw new Exception("Selecione uma marca.");
            if (veiculo.CodTipo == 0) throw new Exception("Selecione um tipo.");
            if (veiculo.CodTransportador == 0) throw new Exception("Selecione um transportador.");
            if (veiculo.Ano < 1900 || veiculo.Ano > DateTime.Now.Year + 1)
                throw new Exception($"Ano inválido. Informe um valor entre 1900 e {DateTime.Now.Year + 1}.");
        }
    }
}
