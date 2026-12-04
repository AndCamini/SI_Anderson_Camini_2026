using System.Data;
using Dapper;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Models;

namespace ProjetoSalaoDeBeleza.Services
{
    public class AgendamentosService
    {
        private readonly Conexao _conexao;

        private const string SqlSelect = @"
            SELECT a.*, cl.*, fu.*, s.*
            FROM ""Agendamentos"" a
            INNER JOIN ""Pessoas"" cl ON cl.""CodPessoa"" = a.""CodCliente""
            INNER JOIN ""Pessoas"" fu ON fu.""CodPessoa"" = a.""CodFuncionario""
            INNER JOIN ""Servicos"" s ON s.""CodServico"" = a.""CodServico""
            WHERE a.""DataHoraInicio"" >= @inicio AND a.""DataHoraInicio"" < @fim";

        public AgendamentosService(Conexao conexao)
        {
            _conexao = conexao;
        }

        public static bool OcupaHorario(StatusAgendamento status) =>
            status != StatusAgendamento.Cancelado && status != StatusAgendamento.NaoCompareceu;

        public static Agendamentos? EncontrarConflito(IEnumerable<Agendamentos> existentes, DateTime inicio, int duracao, int codAgendamentoIgnorado)
        {
            var fim = inicio.AddMinutes(duracao);
            return existentes.FirstOrDefault(a =>
                a.CodAgendamento != codAgendamentoIgnorado &&
                OcupaHorario(a.Status) &&
                a.DataHoraInicio < fim &&
                inicio < a.DataHoraFim);
        }

        private static async Task<List<Agendamentos>> Buscar(IDbConnection db, string filtro, object parametros)
        {
            var lista = await db.QueryAsync<Agendamentos, Clientes, Funcionarios, Servicos, Agendamentos>(
                SqlSelect + filtro + @" ORDER BY a.""DataHoraInicio""",
                (agendamento, cliente, funcionario, servico) =>
                {
                    agendamento.oCliente = cliente;
                    agendamento.oFuncionario = funcionario;
                    agendamento.oServico = servico;
                    return agendamento;
                },
                parametros,
                splitOn: "CodPessoa,CodPessoa,CodServico");
            return lista.ToList();
        }

        public async Task<List<Agendamentos>> GetAgendamentosDoDiaAsync(DateTime dia)
        {
            var inicio = dia.Date;
            var fim = inicio.AddDays(1);

            using var db = _conexao.Abrir();
            return await Buscar(db, string.Empty, new { inicio, fim });
        }

        public async Task AddAgendamentoAsync(Agendamentos agendamento)
        {
            Validar(agendamento);

            if (agendamento.DataHoraInicio.Date < DateTime.Today)
                throw new Exception("Não é possível agendar em uma data que já passou.");

            using var db = _conexao.Abrir();

            if (!await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Pessoas""
                               WHERE ""CodPessoa"" = @CodCliente AND ""Discriminator"" = 'Cliente' AND ""Ativo"")", agendamento))
                throw new Exception("Cliente não encontrado ou inativo.");

            if (!await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Pessoas""
                               WHERE ""CodPessoa"" = @CodFuncionario AND ""Discriminator"" = 'Funcionario' AND ""Ativo"")", agendamento))
                throw new Exception("Funcionário não encontrado ou inativo.");

            if (!await db.ExecuteScalarAsync<bool>(@"
                SELECT EXISTS (SELECT 1 FROM ""Servicos"" WHERE ""CodServico"" = @CodServico AND ""Ativo"")", agendamento))
                throw new Exception("Serviço não encontrado ou inativo.");

            await ValidarConflitos(db, agendamento);

            agendamento.DataCadastro = DateTime.UtcNow;
            agendamento.DataUltimaAlteracao = DateTime.UtcNow;
            agendamento.UsuarioUltimaAlteracao = "sistema";

            agendamento.CodAgendamento = await db.ExecuteScalarAsync<int>(@"
                INSERT INTO ""Agendamentos""
                    (""CodCliente"", ""CodFuncionario"", ""CodServico"", ""DataHoraInicio"", ""Duracao"", ""Valor"", ""Status"",
                     ""Observacoes"", ""DataCadastro"", ""DataUltimaAlteracao"", ""UsuarioUltimaAlteracao"")
                VALUES
                    (@CodCliente, @CodFuncionario, @CodServico, @DataHoraInicio, @Duracao, @Valor, @Status,
                     @Observacoes, @DataCadastro, @DataUltimaAlteracao, @UsuarioUltimaAlteracao)
                RETURNING ""CodAgendamento""", Parametros(agendamento));
        }

        public async Task UpdateAgendamentoAsync(Agendamentos agendamento)
        {
            Validar(agendamento);

            using var db = _conexao.Abrir();

            var inicioAtual = await db.QueryFirstOrDefaultAsync<DateTime?>(
                @"SELECT ""DataHoraInicio"" FROM ""Agendamentos"" WHERE ""CodAgendamento"" = @CodAgendamento", agendamento);
            if (inicioAtual == null) throw new Exception("Agendamento não encontrado.");

            if (inicioAtual.Value != agendamento.DataHoraInicio && agendamento.DataHoraInicio.Date < DateTime.Today)
                throw new Exception("Não é possível remarcar para uma data que já passou.");

            await ValidarConflitos(db, agendamento);

            agendamento.DataUltimaAlteracao = DateTime.UtcNow;
            agendamento.UsuarioUltimaAlteracao = "sistema";

            await db.ExecuteAsync(@"
                UPDATE ""Agendamentos"" SET
                    ""CodCliente"" = @CodCliente,
                    ""CodFuncionario"" = @CodFuncionario,
                    ""CodServico"" = @CodServico,
                    ""DataHoraInicio"" = @DataHoraInicio,
                    ""Duracao"" = @Duracao,
                    ""Valor"" = @Valor,
                    ""Status"" = @Status,
                    ""Observacoes"" = @Observacoes,
                    ""DataUltimaAlteracao"" = @DataUltimaAlteracao,
                    ""UsuarioUltimaAlteracao"" = @UsuarioUltimaAlteracao
                WHERE ""CodAgendamento"" = @CodAgendamento", Parametros(agendamento));
        }

        public async Task DeleteAgendamentoAsync(int id)
        {
            using var db = _conexao.Abrir();
            var linhas = await db.ExecuteAsync(@"DELETE FROM ""Agendamentos"" WHERE ""CodAgendamento"" = @id", new { id });
            if (linhas == 0) throw new Exception("Agendamento não encontrado.");
        }

        private static object Parametros(Agendamentos agendamento) => new
        {
            agendamento.CodAgendamento,
            agendamento.CodCliente,
            agendamento.CodFuncionario,
            agendamento.CodServico,
            agendamento.DataHoraInicio,
            agendamento.Duracao,
            agendamento.Valor,
            Status = agendamento.Status.ToString(),
            agendamento.Observacoes,
            agendamento.DataCadastro,
            agendamento.DataUltimaAlteracao,
            agendamento.UsuarioUltimaAlteracao
        };

        private static void Validar(Agendamentos agendamento)
        {
            if (agendamento.CodCliente == 0) throw new Exception("Selecione o cliente.");
            if (agendamento.CodFuncionario == 0) throw new Exception("Selecione o funcionário.");
            if (agendamento.CodServico == 0) throw new Exception("Selecione o serviço.");

            if (agendamento.DataHoraInicio == default)
                throw new Exception("Informe a data e o horário.");

            if (agendamento.Duracao < 1 || agendamento.Duracao > 720)
                throw new Exception("Duração deve ser entre 1 e 720 minutos.");

            if (agendamento.DataHoraFim.Date != agendamento.DataHoraInicio.Date)
                throw new Exception("O atendimento precisa terminar no mesmo dia em que começa.");

            if (agendamento.Valor < 0)
                throw new Exception("Valor não pode ser negativo.");

            agendamento.Observacoes = Validacoes.Limpar(agendamento.Observacoes);
            Validacoes.ValidarTamanho(agendamento.Observacoes, 500, "Observações");
        }

        private static async Task ValidarConflitos(IDbConnection db, Agendamentos agendamento)
        {
            if (!OcupaHorario(agendamento.Status)) return;

            var inicio = agendamento.DataHoraInicio.Date;
            var fim = inicio.AddDays(1);

            var doDia = await Buscar(db,
                @" AND (a.""CodFuncionario"" = @CodFuncionario OR a.""CodCliente"" = @CodCliente)",
                new { inicio, fim, agendamento.CodFuncionario, agendamento.CodCliente });

            var conflitoFuncionario = EncontrarConflito(
                doDia.Where(a => a.CodFuncionario == agendamento.CodFuncionario),
                agendamento.DataHoraInicio, agendamento.Duracao, agendamento.CodAgendamento);

            if (conflitoFuncionario != null)
                throw new Exception($"{conflitoFuncionario.oFuncionario?.Nome} já tem um atendimento das " +
                                    $"{conflitoFuncionario.DataHoraInicio:HH:mm} às {conflitoFuncionario.DataHoraFim:HH:mm} " +
                                    $"com {conflitoFuncionario.oCliente?.Nome}.");

            var conflitoCliente = EncontrarConflito(
                doDia.Where(a => a.CodCliente == agendamento.CodCliente),
                agendamento.DataHoraInicio, agendamento.Duracao, agendamento.CodAgendamento);

            if (conflitoCliente != null)
                throw new Exception($"O cliente já tem um atendimento das {conflitoCliente.DataHoraInicio:HH:mm} " +
                                    $"às {conflitoCliente.DataHoraFim:HH:mm} com {conflitoCliente.oFuncionario?.Nome}.");
        }
    }
}
