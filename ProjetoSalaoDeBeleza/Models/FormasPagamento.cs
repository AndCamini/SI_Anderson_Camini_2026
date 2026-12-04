using System.ComponentModel.DataAnnotations;

namespace ProjetoSalaoDeBeleza.Models
{
    public class FormasPagamento
    {
        [Key]
        public int CodFormaPagamento { get; set; }

        [Required(ErrorMessage = "Descrição é obrigatória.")]
        [MaxLength(30, ErrorMessage = "Descrição pode ter no máximo 30 caracteres.")]
        public string FormaPagamento { get; set; } = string.Empty;

        public bool Ativo { get; set; } = true;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
        public DateTime? DataUltimaAlteracao { get; set; }
        public string? UsuarioUltimaAlteracao { get; set; }
    }
}