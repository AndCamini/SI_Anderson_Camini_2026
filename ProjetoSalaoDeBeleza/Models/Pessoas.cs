    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using ProjetoSalaoDeBeleza.Models;

    namespace ProjetoSalaoDeBeleza.Models
    {
        public class Pessoas
        {
            [Key]
            public int CodPessoa { get; set; }
            [MaxLength(60)]
            public string Nome { get; set; }
            [MaxLength(14)]
            public string CPF { get; set; }
            public bool PessoaJuridica { get; set; } = false;
            [MaxLength(50)]
            public string? Email { get; set; }
            [MaxLength(15)]
            public string? Telefone { get; set; }
            public DateTime DataNascimento { get; set; }

            [MaxLength(8)]
            public string? CEP { get; set; }

            [MaxLength(50)]
            public string? Logradouro { get; set; }

            [MaxLength(6)]
            public string? Numero { get; set; }

            [MaxLength(30)]
            public string? Complemento { get; set; }

            public DateTime? DataUltimaAlteracao { get; set; }
            public string? UsuarioUltimaAlteracao { get; set; }

            [MaxLength(30)]
            public string? Bairro { get; set; }
            public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
            public bool Ativo { get; set; } = true;
            public Cidades oCidade { get; set; }
            public int CodCidade { get; set; }
        }
    }