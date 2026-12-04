using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjetoSalaoDeBeleza.Models
{
    public class Transportadores
    {
        [Key]
        public int CodTransportador { get; set; }

        [Required(ErrorMessage = "Nome é obrigatório.")]
        [MaxLength(100)]
        public string Nome { get; set; } = string.Empty;

        [MaxLength(11)]
        public string? CPF { get; set; }

        [MaxLength(14)]
        public string? CNPJ { get; set; }

        [MaxLength(50)]
        public string? Email { get; set; }

        [MaxLength(15)]
        public string? Telefone { get; set; }

        [MaxLength(8)]
        public string? CEP { get; set; }

        [MaxLength(50)]
        public string? Rua { get; set; }

        [MaxLength(6)]
        public string? Numero { get; set; }

        [MaxLength(30)]
        public string? Complemento { get; set; }

        [MaxLength(30)]
        public string? Bairro { get; set; }

        public int CodCidade { get; set; }
        public Cidades? oCidade { get; set; }

        public bool Ativo { get; set; } = true;

        public List<Veiculos> Veiculos { get; set; } = new();
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
        public DateTime? DataUltimaAlteracao { get; set; }
        public string? UsuarioUltimaAlteracao { get; set; }
    }
}