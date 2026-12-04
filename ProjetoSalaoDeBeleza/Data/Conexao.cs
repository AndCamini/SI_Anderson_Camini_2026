using Npgsql;

namespace ProjetoSalaoDeBeleza.Data
{
    public class Conexao
    {
        private readonly string _connectionString;

        public Conexao(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não encontrada.");
        }

        public NpgsqlConnection Abrir() => new NpgsqlConnection(_connectionString);
    }
}
