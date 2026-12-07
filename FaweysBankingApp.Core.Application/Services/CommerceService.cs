using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services
{
    public class CommerceService : ICommerceService
    {
        private readonly ICommerceRepository _commerces;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApiUserService _apiUserService;
        private readonly IMapper _mapper;
        private readonly ILogger<CommerceService> _logger;
        public CommerceService(ICommerceRepository commerces, IUnitOfWork unitOfWork, IApiUserService apiUserService, IMapper mapper, ILogger<CommerceService> logger)
        {
            _commerces = commerces;
            _unitOfWork = unitOfWork;
            _apiUserService = apiUserService;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PagedResult<CommerceDto>> GetPagedAsync(int page, int pageSize, string status, CancellationToken cancellationToken = default)
        {
            bool? isActive = status.ToLowerInvariant() switch
            {
                "activo" => true,
                "inactivo" => false,
                _ => null
            };

            var result = await _commerces.GetPagedAsync(page, pageSize, isActive, cancellationToken);
            return _mapper.Map<PagedResult<CommerceDto>>(result);
        }
        public async Task<CommerceDetailDto> GetDetailAsync(int id, CancellationToken cancellationToken = default)
        {
            var commerce = await GetOrThrowAsync(id, cancellationToken);
            var detail = _mapper.Map<CommerceDetailDto>(commerce);

            if (commerce.UserId is not null)
            {
                var user = await _apiUserService.FindByIdAsync(commerce.UserId, cancellationToken);
                if (user is not null)
                {
                    detail.AssociatedUser = new AssociatedUserDto
                    {
                        Id = user.Id,
                        UserName = user.UserName,
                        Email = user.Email,
                        IsActive = user.IsActive
                    };
                }
            }

            return detail;
        }
        public async Task<CommerceDto> CreateAsync(SaveCommerceDto dto, string? createdByUserId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(createdByUserId))
                throw new InvalidOperationException("No se pudo identificar al usuario que registra el comercio.");

            await EnsureUniqueAsync(dto, excludedId: 0, cancellationToken);

            var commerce = new Commerce
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                Email = dto.Email.Trim(),
                PhoneNumber = dto.PhoneNumber.Trim(),
                Rnc = dto.Rnc.Trim(),
                IsActive = true,
                CreatedByUserId = createdByUserId
            };

            await _commerces.AddAsync(commerce, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Commerce {CommerceId} created.", commerce.Id);
            return _mapper.Map<CommerceDto>(commerce);
        }
        public async Task UpdateAsync(int id, SaveCommerceDto dto, CancellationToken cancellationToken = default)
        {
            var commerce = await GetOrThrowAsync(id, cancellationToken);
            await EnsureUniqueAsync(dto, excludedId: id, cancellationToken);

            commerce.Name = dto.Name.Trim();
            commerce.Description = dto.Description?.Trim();
            commerce.Email = dto.Email.Trim();
            commerce.PhoneNumber = dto.PhoneNumber.Trim();
            commerce.Rnc = dto.Rnc.Trim();

            await _commerces.UpdateAsync(commerce, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Commerce {CommerceId} updated.", commerce.Id);
        }
        public async Task ChangeStatusAsync(int id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default)
        {
            var commerce = await GetOrThrowAsync(id, cancellationToken);

            commerce.IsActive = isActive;
            await _commerces.UpdateAsync(commerce, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            if (!isActive && commerce.UserId is not null)
            {

                await _apiUserService.SetStatusAsync(commerce.UserId, false, currentUserId, cancellationToken);
            }

            _logger.LogInformation("Commerce {CommerceId} status changed. IsActive={IsActive}.", commerce.Id, isActive);
        }


        #region Private methods & const messages 
        private async Task<Commerce> GetOrThrowAsync(int id, CancellationToken cancellationToken) =>
            await _commerces.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException(CommerceNotFoundMessage);
        private async Task EnsureUniqueAsync(SaveCommerceDto dto, int excludedId, CancellationToken cancellationToken)
        {
            var rnc = dto.Rnc.Trim();
            var email = dto.Email.Trim();
            var errors = new List<string>();

            if (await _commerces.ExistsAsync(c => c.Id != excludedId && c.Rnc == rnc, cancellationToken))
                errors.Add(DuplicateRncMessage);

            if (await _commerces.ExistsAsync(c => c.Id != excludedId && c.Email == email, cancellationToken))
                errors.Add(DuplicateEmailMessage);

            if (errors.Count > 0)
            {
                throw new ConflictException(string.Join(" ", errors));
            }
        }
        private const string CommerceNotFoundMessage = "El comercio indicado no existe.";
        private const string DuplicateRncMessage = "Ya existe un comercio registrado con este RNC.";
        private const string DuplicateEmailMessage = "Ya existe un comercio registrado con este correo electrónico.";
        #endregion
    }
}