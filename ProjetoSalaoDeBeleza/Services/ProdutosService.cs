using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class ProdutosService
    {
        private readonly Conexao _conexao;

        public ProdutosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public async Task<List<Produtos>> GetProdutosAsync()
        {
            using var db = _conexao.Abrir();
            var lista = await db.QueryAsync<Produtos, Categorias, Produtos>(@"
                SELECT p.*, c.*
                FROM ""Produtos"" p
                INNER JOIN ""Categorias"" c ON c.""CodCategoria"" = p.""CodCategoria""
                ORDER BY p.""CodProduto""",
                (produto, categoria) =>
                {
                    produto.oCategoria = categoria;
                    return produto;
                },
                splitOn: "CodCategoria");
            return lista.ToList();
        }

        public async Task AddProdutoAsync(Produtos produto)
        {
            Normalizar(produto);
            Validar(produto);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, produto);

            produto.DataCadastro = DateTime.UtcNow;
            produto.DataUltimaAlteracao = DateTime.UtcNow;
            produto.UsuarioUltimaAlteracao = "sistema";

            produto.CodProduto = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Produtos""
                    (""Produto"", ""Referencia"", ""CodigoBarras"", ""Descricao"", ""PrecoCusto"", ""ValorMedio"", ""PrecoVenda"",
                     ""Estoque"", ""UnidadeMedida"", ""CodCategoria"", ""Ativo"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@Produto, @Referencia, @CodigoBarras, @Descricao, @PrecoCusto, @ValorMedio, @PrecoVenda,
                     @Estoque, @UnidadeMedida, @CodCategoria, @Ativo, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodProduto""", produto);
        }

        public async Task UpdateProdutoAsync(Produtos produto)
        {
            Normalizar(produto);
            Validar(produto);

            using var db = _conexao.Abrir();
            await ValidarDuplicidade(db, produto);

            produto.DataUltimaAlteracao = DateTime.UtcNow;
            produto.UsuarioUltimaAlteracao = "sistema";

            var linhas = await db.ExecuteAsync(@"
                UPDATE ""Produtos"" SET
                    ""Produto"" = @Produto,
                    ""Descricao"" = @Descricao,
                    ""PrecoVenda"" = @PrecoVenda,
                    ""UnidadeMedida"" = @UnidadeMedida,
                    ""Ativo"" = @Ativo,
                    ""CodCategoria"" = @CodCategoria,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodProduto"" = @CodProduto", produto);

            if (linhas == 0) throw new Exception("Produto não encontrado.");
        }

        public async Task DeleteProdutoAsync(int id)
        {
            using var db = _conexao.Abrir();

            if (await db.ExecuteScalarAsync<bool>(@"SELECT EXISTS (SELECT 1 FROM ""ComprasItens"" WHERE ""CodProduto"" = @id)", new { id }))
                throw new Exception("Não é possível excluir um produto que aparece em compras. Desative o cadastro.");

            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Produtos"" WHERE ""CodProduto"" = @id", new { id });
            if (linhas == 0) throw new Exception("Produto não encontrado.");
        }

        private static async Task ValidarDuplicidade(IDbConnection db, Produtos produto)
        {
            if (await db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (SELECT 1 FROM ""Produtos"" WHERE ""Produto"" = @Produto AND ""CodProduto"" <> @CodProduto)", produto))
                throw new Exception("Já existe um produto com esse nome.");

            if (produto.CodigoBarras != null &&
                await db.ExecuteScalarAsync<bool>(
                    @"SELECT EXISTS (SELECT 1 FROM ""Produtos"" WHERE ""CodigoBarras"" = @CodigoBarras AND ""CodProduto"" <> @CodProduto)", produto))
                throw new Exception("Já existe um produto com esse código de barras.");
        }

        private static void Normalizar(Produtos produto)
        {
            produto.Produto = produto.Produto?.ToUpper() ?? string.Empty;
            produto.Descricao = produto.Descricao?.ToUpper();
            produto.UnidadeMedida = produto.UnidadeMedida?.ToUpper() ?? string.Empty;
        }

        private static void Validar(Produtos produto)
        {
            Validacoes.ValidarObrigatorio(produto.Produto, "Nome é obrigatório.");
            Validacoes.ValidarObrigatorio(produto.UnidadeMedida, "Unidade de medida é obrigatória.");

            if (produto.PrecoVenda <= 0)
                throw new Exception("Preço de venda deve ser maior que zero.");

            if (produto.PrecoCusto < 0)
                throw new Exception("Preço de custo não pode ser negativo.");

            if (produto.Estoque < 0)
                throw new Exception("Estoque não pode ser negativo.");

            produto.Referencia = Validacoes.Limpar(produto.Referencia)?.ToUpper();
            produto.CodigoBarras = Validacoes.Limpar(produto.CodigoBarras);
            if (produto.CodigoBarras != null && !Validacoes.CodigoBarrasValido(produto.CodigoBarras))
                throw new Exception("Código de barras inválido. Informe um EAN/GTIN de 8, 12, 13 ou 14 dígitos.");

            if (produto.PrecoVenda < produto.PrecoCusto)
                throw new Exception("Preço de venda não pode ser menor que o preço de custo.");

            if (produto.CodCategoria == 0)
                throw new Exception("Selecione uma categoria.");
        }
    }
}
