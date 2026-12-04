using System.ComponentModel.DataAnnotations;

namespace ProjetoSalaoDeBeleza.Models
{
    public class Cargos
    {
        [Key]
        public int CodCargo { get; set; }

        [Required(ErrorMessage = "Descrição é obrigatória.")]
        [MaxLength(50, ErrorMessage = "Descrição pode ter no máximo 50 caracteres.")]
        public string Cargo { get; set; } = string.Empty;

        public bool Ativo { get; set; } = true;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
        public DateTime? DataUltimaAlteracao { get; set; }
        public string? UsuarioUltimaAlteracao { get; set; }
    }
}
