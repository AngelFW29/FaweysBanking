using System.Globalization;
using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Emails;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class CardService : ICardService
    {
        private const string CardExpirationFormat = "MM/yy";

        private readonly ICreditCardRepository _cards;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserQueryService _userQueryService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IProductNumberGenerator _numberGenerator;
        private readonly ICvcService _cvcService;
        private readonly IEmailService _emailService;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IClientDebtService _clientDebtService;
        private readonly IMapper _mapper;
        private readonly ILogger<CardService> _logger;

        public CardService(
            ICreditCardRepository cards,
            IUnitOfWork unitOfWork,
            IUserQueryService userQueryService,
            ICurrentUserService currentUserService,
            IProductNumberGenerator numberGenerator,
            ICvcService cvcService,
            IEmailService emailService,
            IDateTimeProvider dateTimeProvider,
            IClientDebtService clientDebtService,
            IMapper mapper,
            ILogger<CardService> logger)
        {
            _cards = cards ?? throw new ArgumentNullException(nameof(cards));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _userQueryService = userQueryService ?? throw new ArgumentNullException(nameof(userQueryService));
            _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
            _numberGenerator = numberGenerator ?? throw new ArgumentNullException(nameof(numberGenerator));
            _cvcService = cvcService ?? throw new ArgumentNullException(nameof(cvcService));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
            _dateTimeProvider = dateTimeProvider ?? throw new ArgumentNullException(nameof(dateTimeProvider));
            _clientDebtService = clientDebtService ?? throw new ArgumentNullException(nameof(clientDebtService));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<PagedResult<CreditCardDto>> GetPagedAsync(
            CardFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(filter);

            int page = filter.Page < PaginationDefaults.DefaultPage
                ? PaginationDefaults.DefaultPage
                : filter.Page;

            int pageSize = filter.PageSize is < 1 or > PaginationDefaults.MaxPageSize
                ? PaginationDefaults.MaxPageSize
                : filter.PageSize;

            bool searchingByClient = !string.IsNullOrWhiteSpace(filter.IdCard);
            string? clientId = null;

            if (searchingByClient)
            {
                ClientSummaryDto? client = await _userQueryService.GetClientByIdCardAsync(
                    filter.IdCard!.Trim(),
                    cancellationToken);

                if (client is null)
                {
                    throw new BusinessException(CardMessages.ClientNotFoundByIdCard);
                }

                clientId = client.ClientId;
            }

            CardStatus? status;
            bool activeFirst = false;

            switch (filter.StatusFilter)
            {
                case CardStatusFilter.Active:
                    status = CardStatus.Active;
                    break;

                case CardStatusFilter.Cancelled:
                    status = CardStatus.Cancelled;
                    break;

                case CardStatusFilter.All:
                    status = null;
                    activeFirst = searchingByClient;
                    break;

                default:
                    if (searchingByClient)
                    {
                        status = null;
                        activeFirst = true;
                    }
                    else
                    {
                        status = CardStatus.Active;
                    }

                    break;
            }

            if (clientId is not null)
            {
                bool hasCards = await _cards.ClientHasCardsAsync(clientId, cancellationToken);

                if (!hasCards)
                {
                    throw new BusinessException(CardMessages.ClientWithoutCards);
                }
            }

            PagedResult<CreditCard> pageResult = await _cards.GetPagedAsync(
                page,
                pageSize,
                clientId,
                status,
                activeFirst,
                cancellationToken);

            IReadOnlyDictionary<string, string> names =
                await _userQueryService.GetNamesByIdsAsync(
                    pageResult.Data.Select(card => card.ClientId),
                    cancellationToken);

            IReadOnlyList<CreditCardDto> dtos = pageResult.Data
                .Select(card =>
                {
                    string fullName = names.TryGetValue(card.ClientId, out string? name)
                        ? name
                        : string.Empty;

                    if (string.IsNullOrWhiteSpace(fullName))
                    {
                        _logger.LogWarning(
                            "No se encontró el nombre del cliente {ClientId} al listar tarjetas de crédito.",
                            card.ClientId);
                    }

                    return MapCard(card, fullName);
                })
                .ToList();

            return new PagedResult<CreditCardDto>
            {
                Page = pageResult.Page,
                PageSize = pageResult.PageSize,
                TotalRecords = pageResult.TotalRecords,
                Data = dtos
            };
        }

        public async Task<CardDetailDto> GetDetailAsync(
            int cardId,
            int page,
            int pageSize = PaginationDefaults.DefaultPageSize,
            CancellationToken cancellationToken = default)
        {
            CreditCard card = await GetCardOrThrowAsync(cardId, cancellationToken);

            int normalizedPage = page < PaginationDefaults.DefaultPage
                ? PaginationDefaults.DefaultPage
                : page;

            int normalizedPageSize = pageSize is < 1 or > PaginationDefaults.MaxPageSize
                ? PaginationDefaults.MaxPageSize
                : pageSize;

            PagedResult<CardConsumption> consumptions =
                await _cards.GetPagedConsumptionsAsync(
                    card.Id,
                    normalizedPage,
                    normalizedPageSize,
                    cancellationToken);

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                card.ClientId,
                cancellationToken);

            return new CardDetailDto
            {
                Card = MapCard(card, client?.FullName ?? string.Empty),
                Consumptions = new PagedResult<CardConsumptionDto>
                {
                    Page = consumptions.Page,
                    PageSize = consumptions.PageSize,
                    TotalRecords = consumptions.TotalRecords,
                    Data = consumptions.Data
                        .Select(consumption => new CardConsumptionDto
                        {
                            Id = consumption.Id,
                            Date = consumption.CreatedAt,
                            Amount = consumption.Amount,
                            CommerceName = consumption.Commerce?.Name ?? "AVANCE",
                            IsCashAdvance = consumption.CommerceId is null,
                            Status = consumption.Status
                        })
                        .ToList()
                }
            };
        }

        public async Task<CardDetailDto> GetFullDetailAsync(
            int cardId,
            CancellationToken cancellationToken = default)
        {
            CreditCard card = await GetCardOrThrowAsync(cardId, cancellationToken);

            IReadOnlyList<CardConsumption> consumptions =
                await _cards.GetAllConsumptionsAsync(card.Id, cancellationToken);

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                card.ClientId,
                cancellationToken);

            return new CardDetailDto
            {
                Card = MapCard(card, client?.FullName ?? string.Empty),
                Consumptions = new PagedResult<CardConsumptionDto>
                {
                    Page = PaginationDefaults.DefaultPage,
                    PageSize = consumptions.Count,
                    TotalRecords = consumptions.Count,
                    Data = consumptions
                        .Select(consumption => new CardConsumptionDto
                        {
                            Id = consumption.Id,
                            Date = consumption.CreatedAt,
                            Amount = consumption.Amount,
                            CommerceName = consumption.Commerce?.Name ?? "AVANCE",
                            IsCashAdvance = consumption.CommerceId is null,
                            Status = consumption.Status
                        })
                        .ToList()
                }
            };
        }

        public async Task<CardClientSelectionDto> GetClientSelectionAsync(
            string? idCard = null,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ClientSummaryDto> clients =
                await _userQueryService.GetActiveClientsAsync(idCard?.Trim(), cancellationToken);

            decimal averageDebt =
                await _clientDebtService.GetAverageDebtOfActiveClientsAsync(cancellationToken);

            IReadOnlyDictionary<string, decimal> debts =
                await _clientDebtService.GetTotalDebtByClientIdsAsync(
                    clients.Select(client => client.ClientId),
                    cancellationToken);

            return new CardClientSelectionDto
            {
                AverageDebt = averageDebt,
                Clients = clients
                    .Select(client => new ClientSelectionDto
                    {
                        ClientId = client.ClientId,
                        IdCard = client.IdCard,
                        FullName = client.FullName,
                        Email = client.Email,
                        TotalDebt = debts.TryGetValue(client.ClientId, out decimal debt) ? debt : 0m
                    })
                    .ToList()
            };
        }

        public async Task ValidateSelectedClientAsync(
            string? clientId,
            CancellationToken cancellationToken = default)
        {
            _ = await GetActiveClientOrThrowAsync(clientId, cancellationToken);
        }

        public async Task<CardOperationResultDto> AssignCardAsync(
            SaveCreditCardDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            ClientSummaryDto client = await GetActiveClientOrThrowAsync(dto.ClientId, cancellationToken);

            decimal limit = NormalizeLimit(
                dto.CreditLimit,
                CardMessages.CreditLimitRequired,
                CardMessages.CreditLimitMustBePositive);

            string adminId = GetRequiredAdminId();
            DateTime now = _dateTimeProvider.UtcNow;

            string cvc = _cvcService.GenerateCvc();
            string cvcHash = _cvcService.Hash(cvc);
            cvc = string.Empty;

            string expirationDate = now
                .AddYears(3)
                .ToString(CardExpirationFormat, CultureInfo.InvariantCulture);

            CreditCard? createdCard = null;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                string cardNumber = await _numberGenerator.GenerateCreditCardNumberAsync(cancellationToken);

                CreditCard card = _mapper.Map<CreditCard>(dto);
                card.CardNumber = cardNumber;
                card.CvcHash = cvcHash;
                card.ExpirationDate = expirationDate;
                card.CreditLimit = limit;
                card.CurrentDebt = 0m;
                card.Status = CardStatus.Active;
                card.ClientId = client.ClientId;
                card.CreatedByUserId = adminId;
                card.CreatedAt = now;

                await _cards.AddAsync(card, cancellationToken);
                await _unitOfWork.SaveChangesAsync();

                createdCard = card;
            });

            if (createdCard is null)
            {
                throw new InvalidOperationException("La tarjeta no pudo ser creada.");
            }

            CreditCardDto cardDto = MapCard(createdCard, client.FullName);

            bool notificationSent = await TrySendEmailAsync(
                client.Email,
                CardEmailBuilder.BuildAssigned(cardDto, client.FullName, now),
                cardDto.LastFourDigits,
                cancellationToken);

            _logger.LogInformation(
                "Tarjeta asignada. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                "Tarjeta=****{Last4}, Cliente={ClientId}, Limite={Limit}, CorreoEnviado={Sent}, Resultado=OK.",
                adminId,
                _currentUserService.Role,
                _currentUserService.CorrelationId,
                cardDto.LastFourDigits,
                client.ClientId,
                limit,
                notificationSent);

            return new CardOperationResultDto
            {
                Card = cardDto,
                NotificationSent = notificationSent
            };
        }

        public async Task<CreditCardDto> GetForEditAsync(
            int cardId,
            CancellationToken cancellationToken = default)
        {
            CreditCard card = await GetCardOrThrowAsync(cardId, cancellationToken);

            if (card.Status != CardStatus.Active)
            {
                throw new BusinessException(CardMessages.CardCannotBeModified);
            }

            return await MapCardWithClientAsync(card, cancellationToken);
        }

        public async Task<CardOperationResultDto> UpdateCreditLimitAsync(
            int cardId,
            UpdateCreditLimitDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            CreditCard card = await GetCardOrThrowAsync(cardId, cancellationToken);

            if (card.Status != CardStatus.Active)
            {
                throw new BusinessException(CardMessages.CardCannotBeModified);
            }

            decimal limit = NormalizeLimit(
                dto.CreditLimit,
                CardMessages.CardLimitRequired,
                CardMessages.CardLimitMustBePositive);

            decimal currentDebt = Round(card.CurrentDebt);

            if (limit < currentDebt)
            {
                throw new BusinessException(CardMessages.CardLimitBelowDebt);
            }

            card.CreditLimit = limit;

            await _cards.UpdateAsync(card, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                card.ClientId,
                cancellationToken);

            CreditCardDto cardDto = MapCard(card, client?.FullName ?? string.Empty);

            bool notificationSent = false;

            if (client is null)
            {
                _logger.LogWarning(
                    "No se encontró el cliente {ClientId} al notificar el cambio de límite. Tarjeta=****{Last4}.",
                    card.ClientId,
                    cardDto.LastFourDigits);
            }
            else
            {
                notificationSent = await TrySendEmailAsync(
                    client.Email,
                    CardEmailBuilder.BuildLimitUpdated(
                        cardDto,
                        client.FullName,
                        _dateTimeProvider.UtcNow),
                    cardDto.LastFourDigits,
                    cancellationToken);
            }

            _logger.LogInformation(
                "Límite de tarjeta actualizado. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                "Tarjeta=****{Last4}, Limite={Limit}, CorreoEnviado={Sent}, Resultado=OK.",
                _currentUserService.UserId,
                _currentUserService.Role,
                _currentUserService.CorrelationId,
                cardDto.LastFourDigits,
                limit,
                notificationSent);

            return new CardOperationResultDto
            {
                Card = cardDto,
                NotificationSent = notificationSent
            };
        }

        public async Task<CreditCardDto> GetForCancellationAsync(
            int cardId,
            CancellationToken cancellationToken = default)
        {
            CreditCard card = await GetCardOrThrowAsync(cardId, cancellationToken);

            if (card.Status != CardStatus.Active)
            {
                throw new BusinessException(CardMessages.CardAlreadyCancelled);
            }

            return await MapCardWithClientAsync(card, cancellationToken);
        }
        public async Task CancelCardAsync(
            int cardId,
            CancellationToken cancellationToken = default)
        {
            CreditCard card = await GetCardOrThrowAsync(cardId, cancellationToken);

            if (card.Status != CardStatus.Active)
            {
                throw new BusinessException(CardMessages.CardAlreadyCancelled);
            }

            if (Round(card.CurrentDebt) > 0m)
            {
                throw new BusinessException(CardMessages.CannotCancelWithDebt);
            }

            card.Status = CardStatus.Cancelled;

            await _cards.UpdateAsync(card, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Tarjeta cancelada. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                "Tarjeta=****{Last4}, Resultado=OK.",
                _currentUserService.UserId,
                _currentUserService.Role,
                _currentUserService.CorrelationId,
                CardNumberMasker.LastFour(card.CardNumber));
        }

        private async Task<ClientSummaryDto> GetActiveClientOrThrowAsync(
            string? clientId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new BusinessException(CardMessages.ClientRequired);
            }

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                clientId.Trim(),
                cancellationToken);

            if (client is null)
            {
                throw new BusinessException(CardMessages.ClientNotFound);
            }

            if (!client.IsActive)
            {
                throw new BusinessException(CardMessages.ClientInactive);
            }

            return client;
        }

        private async Task<CreditCard> GetCardOrThrowAsync(
            int cardId,
            CancellationToken cancellationToken)
        {
            CreditCard? card = await _cards.GetByIdAsync(cardId, cancellationToken);

            return card ?? throw new BusinessException(CardMessages.CardNotFound);
        }

        private async Task<CreditCardDto> MapCardWithClientAsync(
            CreditCard card,
            CancellationToken cancellationToken)
        {
            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                card.ClientId,
                cancellationToken);

            return MapCard(card, client?.FullName ?? string.Empty);
        }

        private CreditCardDto MapCard(CreditCard card, string clientFullName)
        {
            CreditCardDto dto = _mapper.Map<CreditCardDto>(card);
            dto.ClientFullName = clientFullName;

            return dto;
        }

        private async Task<bool> TrySendEmailAsync(
            string? recipient,
            CardEmailContent content,
            string lastFourDigits,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(recipient))
            {
                _logger.LogWarning(
                    "No se envió el correo de tarjeta: el cliente no tiene correo. Tarjeta=****{Last4}.",
                    lastFourDigits);

                return false;
            }

            try
            {
                return await _emailService.SendAsync(
                    recipient,
                    content.Subject,
                    content.Body,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "No se pudo enviar el correo de tarjeta. Tipo={ExceptionType}, Tarjeta=****{Last4}.",
                    exception.GetType().Name,
                    lastFourDigits);

                return false;
            }
        }

        private string GetRequiredAdminId()
        {
            string? adminId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(adminId))
            {
                throw new InvalidOperationException(
                    "No se pudo identificar al administrador autenticado.");
            }

            return adminId;
        }

        private static decimal NormalizeLimit(
            decimal? value,
            string requiredMessage,
            string positiveMessage)
        {
            if (!value.HasValue)
            {
                throw new BusinessException(requiredMessage);
            }

            decimal normalized = Round(value.Value);

            if (normalized <= 0m)
            {
                throw new BusinessException(positiveMessage);
            }

            return normalized;
        }

        private static decimal Round(decimal value)
            => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
