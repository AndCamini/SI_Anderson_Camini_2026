using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class CategoriasService
    {
        private readonly Conexao _conexao;

        public CategoriasService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Categorias>> GetCategoriasAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Categorias>(@"SELECT * FROM ""Categorias"" ORDER BY ""CodCategoria""");
            return lista.ToList();
        }

        public async Task AddCategoriaAsync(Categorias categoria)
        {
            categoria.Categoria = categoria.Categoria?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(categoria.Categoria, "Nome da categoria é obrigatório.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Categorias"" WHERE ""Categoria"" = @Categoria)", categoria))
                throw new Exception("Já existe uma categoria com esse nome.");

            categoria.DataCadastro = DateTime.UtcNow;
            categoria.DataUltimaAlteracao = DateTime.UtcNow;
            categoria.UsuarioUltimaAlteracao = "sistema";

            categoria.CodCategoria = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Categorias"" (""Categoria"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES (@Categoria, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodCategoria""", categoria);
        }

        public async Task UpdateCategoriaAsync(Categorias categoria)
        {
            categoria.Categoria = categoria.Categoria?.ToUpper() ?? string.Empty;
            Validacoes.ValidarObrigatorio(categoria.Categoria, "Nome da categoria é obrigatório.");

            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Categorias"" WHERE ""Categoria"" = @Categoria AND ""CodCategoria"" <> @CodCategoria)", categoria))
                throw new Exception("Já existe uma categoria com esse nome.");

            categoria.DataUltimaAlteracao = DateTime.UtcNow;
            categoria.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Categorias"" SET
                    ""Categoria"" = @Categoria,
                    ""Ativo"" = @Ativo,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodCategoria"" = @CodCategoria", categoria);

            if (linhas == 0) throw new Exception("Categoria não encontrada.");
        }

        public async Task DeleteCategoriaAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""Produtos"" WHERE ""CodCategoria"" = @id)", new { id }))
                throw new Exception("Não é possível excluir uma categoria que possui produtos vinculados.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Categorias"" WHERE ""CodCategoria"" = @id", new { id });
            if (linhas == 0) throw new Exception("Categoria não encontrada.");
        }
    }
}
