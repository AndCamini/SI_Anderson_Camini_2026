using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjetoSalaoDeBeleza.Models
{
    public class Funcionarios : Pessoas
    {
        public int? CodCargo { get; set; }
        public Cargos? oCargo { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Salario { get; set; }

        public DateTime DataAdmissao { get; set; }

        public DateTime? DataDemissao { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal ComissaoPercentual { get; set; } = 0;

    }
}
