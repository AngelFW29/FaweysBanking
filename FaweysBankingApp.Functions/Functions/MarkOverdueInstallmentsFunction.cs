using FaweysBankingApp.Core.Application.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Functions.Functions
{
    public sealed class MarkOverdueInstallmentsFunction
    {
        private readonly IInstallmentOverdueService _overdueService;
        private readonly ILogger<MarkOverdueInstallmentsFunction> _logger;

        public MarkOverdueInstallmentsFunction(
            IInstallmentOverdueService overdueService,
            ILogger<MarkOverdueInstallmentsFunction> logger)
        {
            _overdueService = overdueService;
            _logger = logger;
        }

        [Function(nameof(MarkOverdueInstallmentsFunction))]
        public async Task Run(
            [TimerTrigger("0 0 0 * * *")] TimerInfo timer,
            CancellationToken cancellationToken)
        {
            int updated = await _overdueService.MarkOverdueInstallmentsAsync(
                cancellationToken);

            _logger.LogInformation(
                "Control diario de cuotas atrasadas completado. Cuotas actualizadas: {Updated}.",
                updated);
        }
    }
}
