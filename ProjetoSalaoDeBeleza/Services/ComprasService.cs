using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class ComprasService
    {
        private readonly Conexao _conexao;

        public ComprasService(Conexao conexao)
        {
            _conexao = conexao;
        }

        private static (int, int, int, int) Chave(int modelo, int serie, int numeroNota, int codFornecedor) =>
            (modelo, serie, numeroNota, codFornecedor);

        public async Task<List<Compras>> GetComprasAsync()
        {
            using var db = _conexao.Abrir();

            var compras = (await db.QueryAsync<Compras, Fornecedores, Cidades, Transportadores, CondicaoPagamento, FormasPagamento, Compras>(@"
                SELECT c.*, f.*, ci.*, t.*, cp.*, fp.*
                FROM ""Compras"" c
                INNER JOIN ""Fornecedores"" f ON f.""CodFornecedor"" = c.""CodFornecedor""
                INNER JOIN ""Cidades"" ci ON ci.""CodCidade"" = f.""CodCidade""
                LEFT JOIN ""Transportadores"" t ON t.""CodTransportador"" = c.""CodTransportador""
                LEFT JOIN ""CondicoesPagamento"" cp ON cp.""CodCondicao"" = c.""CodCondicaoPagamento""
                LEFT JOIN ""FormasPagamento"" fp ON fp.""CodFormaPagamento"" = c.""CodFormaPagamento""
                ORDER BY c.""DataEmissao"" DESC",
                (compra, fornecedor, cidade, transportador, condicao, forma) =>
                {
                    fornecedor.oCidade = cidade;
                    compra.oFornecedor = fornecedor;
                    compra.oTransportador = transportador;
                    compra.oCondicaoPagamento = condicao;
                    compra.oFormaPagamento = forma;
                    return compra;
                },
                splitOn: "CodFornecedor,CodCidade,CodTransportador,CodCondicao,CodFormaPagamento")).ToList();

            var itens = (await db.QueryAsync<ComprasItens, Produtos, ComprasItens>(@"
                SELECT i.*, p.*
                FROM ""ComprasItens"" i
                INNER JOIN ""Produtos"" p ON p.""CodProduto"" = i.""CodProduto""
                ORDER BY i.""CodItem""",
                (item, produto) =>
                {
                    item.oProduto = produto;
                    return item;
                },
                splitOn: "CodProduto")).ToLookup(i => Chave(i.Modelo, i.Serie, i.NumeroNota, i.CodFornecedor));

            var parcelas = (await db.QueryAsync<ComprasParcelas>(@"
                SELECT * FROM ""ComprasParcelas"" ORDER BY ""Numero"""))
                .ToLookup(p => Chave(p.Modelo, p.Serie, p.NumeroNota, p.CodFornecedor));

            foreach (var compra in compras)
            {
                var chave = Chave(compra.Modelo, compra.Serie, compra.NumeroNota, compra.CodFornecedor);
                compra.Itens = itens[chave].ToList();
                compra.Parcelas = parcelas[chave].ToList();
            }

            return compras;
        }

        public async Task<bool> ExisteCompraAsync(int modelo, int serie, int numeroNota, int codFornecedor)
        {
            using var db = _conexao.Abrir();
            return await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Compras""
                               WHERE ""Modelo"" = @modelo AND ""Serie"" = @serie
                                 AND ""NumeroNota"" = @numeroNota AND ""CodFornecedor"" = @codFornecedor)",
                new { modelo, serie, numeroNota, codFornecedor });
        }

        public async Task AddCompraAsync(Compras compraTela)
        {
            Validar(compraTela);

            if (await ExisteCompraAsync(compraTela.Modelo, compraTela.Serie, compraTela.NumeroNota, compraTela.CodFornecedor))
                throw new Exception("Esta nota já foi lançada para este fornecedor.");

            ComprasCalculos.RatearCustos(compraTela);

            var totalParcelas = compraTela.Parcelas.Sum(p => p.Valor);
            if (Math.Abs(totalParcelas - ComprasCalculos.TotalNota(compraTela)) > 0.01m)
                throw new Exception("A soma das parcelas não confere com o total da nota. Gere as parcelas novamente.");

            var compra = new Compras
            {
                Modelo = compraTela.Modelo,
                Serie = compraTela.Serie,
                NumeroNota = compraTela.NumeroNota,
                CodFornecedor = compraTela.CodFornecedor,
                DataEmissao = compraTela.DataEmissao.Date,
                DataChegada = compraTela.DataChegada.Date,
                CodTransportador = compraTela.CodTransportador,
                Frete = compraTela.Frete,
                Seguro = compraTela.Seguro,
                OutrasDespesas = compraTela.OutrasDespesas,
                CodCondicaoPagamento = compraTela.CodCondicaoPagamento,
                CodFormaPagamento = compraTela.CodFormaPagamento,
                Observacoes = compraTela.Observacoes?.ToUpper(),
                DataCadastro = DateTime.UtcNow,
                DataUltimaAlteracao = DateTime.UtcNow,
                UsuarioUltimaAlteracao = "sistema"
            };

            var itens = compraTela.Itens.Select(i => new ComprasItens
            {
                Modelo = compra.Modelo,
                Serie = compra.Serie,
                NumeroNota = compra.NumeroNota,
                CodFornecedor = compra.CodFornecedor,
                CodProduto = i.CodProduto,
                Quantidade = i.Quantidade,
                PrecoUnitario = i.PrecoUnitario,
                DescontoPercentual = i.DescontoPercentual,
                DescontoUnitario = i.DescontoUnitario,
                CustoRateado = i.CustoRateado,
                CustoUnitario = i.CustoUnitario
            }).ToList();

            var parcelas = compraTela.Parcelas.Select(p => new ComprasParcelas
            {
                Modelo = compra.Modelo,
                Serie = compra.Serie,
                NumeroNota = compra.NumeroNota,
                CodFornecedor = compra.CodFornecedor,
                Numero = p.Numero,
                Vencimento = p.Vencimento.Date,
                Valor = p.Valor
            }).ToList();

            using var db = _conexao.Abrir();

            var codigos = itens.Select(i => i.CodProduto).Distinct().ToArray();
            var encontrados = await db.QueryAsync<int>(
                @"SELECT ""CodProduto"" FROM ""Produtos"" WHERE ""CodProduto"" = ANY(@codigos)", new { codigos });
            var faltando = codigos.Except(encontrados).ToList();
            if (faltando.Any())
                throw new Exception($"Produto {faltando.First()} não encontrado.");

            await db.OpenAsync();
            using var tx = await db.BeginTransactionAsync();

            await db.ExecuteAsync(@"
                INSERT INTO ""Compras""
                    (""Modelo"", ""Serie"", ""NumeroNota"", ""CodFornecedor"", ""DataEmissao"", ""DataChegada"", ""CodTransportador"",
                     ""Frete"", ""Seguro"", ""OutrasDespesas"", ""CodCondicaoPagamento"", ""CodFormaPagamento"", ""Observacoes"",
                     ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@Modelo, @Serie, @NumeroNota, @CodFornecedor, @DataEmissao, @DataChegada, @CodTransportador,
                     @Frete, @Seguro, @OutrasDespesas, @CodCondicaoPagamento, @CodFormaPagamento, @Observacoes,
                     @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)", compra, tx);

            await db.ExecuteAsync(@"
                INSERT INTO ""ComprasItens""
                    (""Modelo"", ""Serie"", ""NumeroNota"", ""CodFornecedor"", ""CodProduto"", ""Quantidade"", ""PrecoUnitario"",
                     ""DescontoPercentual"", ""DescontoUnitario"", ""CustoRateado"", ""CustoUnitario"")
                VALUES
                    (@Modelo, @Serie, @NumeroNota, @CodFornecedor, @CodProduto, @Quantidade, @PrecoUnitario,
                     @DescontoPercentual, @DescontoUnitario, @CustoRateado, @CustoUnitario)", itens, tx);

            await db.ExecuteAsync(@"
                INSERT INTO ""ComprasParcelas"" (""Modelo"", ""Serie"", ""NumeroNota"", ""CodFornecedor"", ""Numero"", ""Vencimento"", ""Valor"")
                VALUES (@Modelo, @Serie, @NumeroNota, @CodFornecedor, @Numero, @Vencimento, @Valor)", parcelas, tx);

            foreach (var item in itens)
            {
                var linhas = await db.ExecuteAsync(@"
                    UPDATE ""Produtos"" SET
                        ""Estoque"" = ""Estoque"" + @Quantidade,
                        ""PrecoCusto"" = @CustoUnitario,
                        ""DataUltimaAlteracao"" = @agora,
                        ""UsuarioUltimaAlteracao"" = 'sistema'
                    WHERE ""CodProduto"" = @CodProduto",
                    new { item.Quantidade, item.CustoUnitario, item.CodProduto, agora = DateTime.UtcNow }, tx);

                if (linhas == 0)
                    throw new Exception($"Produto {item.CodProduto} não encontrado.");
            }

            foreach (var codProduto in itens.Select(i => i.CodProduto).Distinct())
            {
                var entradas = await db.QueryAsync<(int Quantidade, decimal CustoUnitario)>(@"
                    SELECT ""Quantidade"", ""CustoUnitario"" FROM ""ComprasItens"" WHERE ""CodProduto"" = @codProduto",
                    new { codProduto }, tx);

                await db.ExecuteAsync(@"
                    UPDATE ""Produtos"" SET ""ValorMedio"" = @valorMedio WHERE ""CodProduto"" = @codProduto",
                    new { valorMedio = ComprasCalculos.ValorMedio(entradas), codProduto }, tx);
            }

            await tx.CommitAsync();
        }

        private static void Validar(Compras compra)
        {
            if (compra.Modelo <= 0) throw new Exception("Informe o modelo da nota.");
            if (compra.Serie <= 0) throw new Exception("Informe a série da nota.");

            if (compra.NumeroNota <= 0 || compra.NumeroNota > 999999999)
                throw new Exception("Número da nota deve ter entre 1 e 9 dígitos.");

            if (compra.CodFornecedor == 0) throw new Exception("Selecione um fornecedor.");

            if (compra.DataEmissao.Date > DateTime.Today)
                throw new Exception("Data de emissão não pode ser posterior a hoje.");

            if (compra.DataChegada.Date < compra.DataEmissao.Date)
                throw new Exception("Data de chegada não pode ser anterior à data de emissão.");

            if (compra.DataChegada.Date > DateTime.Today)
                throw new Exception("Data de chegada não pode ser posterior a hoje.");

            if (!compra.Itens.Any()) throw new Exception("Adicione ao menos um produto.");

            if (compra.Itens.Any(i => i.CodProduto == 0))
                throw new Exception("Selecione o produto em todas as linhas.");

            if (compra.Itens.Any(i => i.Quantidade <= 0))
                throw new Exception("Todos os itens devem ter quantidade maior que zero.");

            if (compra.Itens.Any(i => i.PrecoUnitario <= 0))
                throw new Exception("Todos os itens devem ter valor unitário maior que zero.");

            if (compra.Itens.Any(i => i.DescontoUnitario < 0 || i.DescontoUnitario > i.PrecoUnitario))
                throw new Exception("O desconto unitário não pode ser negativo nem maior que o valor unitário do item.");

            if (compra.Frete < 0 || compra.Seguro < 0 || compra.OutrasDespesas < 0)
                throw new Exception("Frete, seguro e outras despesas não podem ser negativos.");

            if (compra.CodCondicaoPagamento == null)
                throw new Exception("Selecione a condição de pagamento.");

            if (!compra.Parcelas.Any())
                throw new Exception("Gere as parcelas antes de salvar.");

            if (compra.Parcelas.Any(p => p.Vencimento.Date < compra.DataEmissao.Date))
                throw new Exception("Nenhum vencimento pode ser anterior à data de emissão.");
        }
    }
}
