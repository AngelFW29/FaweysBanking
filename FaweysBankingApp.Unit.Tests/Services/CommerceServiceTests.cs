using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Linq.Expressions;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public class CommerceServiceTests
    {
        private readonly Mock<ICommerceRepository> _commerces = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<IApiUserService> _apiUsers = new();
        private readonly Mock<IMapper> _mapper = new();
        private readonly CommerceService _service;

        public CommerceServiceTests()
        {
            _service = new CommerceService(_commerces.Object, _unitOfWork.Object,
                _apiUsers.Object, _mapper.Object, NullLogger<CommerceService>.Instance);
        }

        #region GetPagedAsync

        [Theory]
        [InlineData("activo", true)]
        [InlineData("ACTIVO", true)]
        [InlineData("inactivo", false)]
        [InlineData("todos", null)]
        [InlineData("xyz", null)]
        public async Task GetPagedAsync_Status_FiltersByExpectedState(string status, bool? expectedIsActive)
        {
            _commerces
                .Setup(r => r.GetPagedAsync(1, 20, expectedIsActive, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<Commerce>());
            _mapper
                .Setup(m => m.Map<PagedResult<CommerceDto>>(It.IsAny<object>()))
                .Returns(new PagedResult<CommerceDto>());

            var result = await _service.GetPagedAsync(1, 20, status);

            result.Should().NotBeNull();
            _commerces.Verify(
                r => r.GetPagedAsync(1, 20, expectedIsActive, It.IsAny<CancellationToken>()), Times.Once);
        }
        #endregion

        #region GetDetailAsync

        [Fact]
        public async Task GetDetailAsync_CommerceDoesNotExist_ThrowsNotFound()
        {
            SetupGetById(99, null);

            Func<Task> act = () => _service.GetDetailAsync(99);

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(NotFoundMessage);
        }

        [Fact]
        public async Task GetDetailAsync_CommerceWithUser_IncludesAssociatedUser()
        {
            SetupGetById(1, NewCommerce(userId: "user-1"));
            _mapper
                .Setup(m => m.Map<CommerceDetailDto>(It.IsAny<object>()))
                .Returns(new CommerceDetailDto { Id = 1, HasAssociatedUser = true });
            _apiUsers
                .Setup(u => u.FindByIdAsync("user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserDto
                {
                    Id = "user-1",
                    UserName = "commerce01",
                    Email = "commerce01@artemis.com",
                    IsActive = true
                });

            var result = await _service.GetDetailAsync(1);

            result.AssociatedUser.Should().NotBeNull();
            result.AssociatedUser!.UserName.Should().Be("commerce01");
            result.AssociatedUser.IsActive.Should().BeTrue();
        }

        [Fact]
        public async Task GetDetailAsync_CommerceWithoutUser_DoesNotQueryUsers()
        {
            SetupGetById(1, NewCommerce(userId: null));
            _mapper
                .Setup(m => m.Map<CommerceDetailDto>(It.IsAny<object>()))
                .Returns(new CommerceDetailDto { Id = 1 });

            var result = await _service.GetDetailAsync(1);

            result.AssociatedUser.Should().BeNull();
            _apiUsers.Verify(
                u => u.FindByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetDetailAsync_AssociatedUserWasDeleted_ReturnsNullUser()
        {
            SetupGetById(1, NewCommerce(userId: "user-1"));
            _mapper
                .Setup(m => m.Map<CommerceDetailDto>(It.IsAny<object>()))
                .Returns(new CommerceDetailDto { Id = 1 });
            _apiUsers
                .Setup(u => u.FindByIdAsync("user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserDto?)null);

            var result = await _service.GetDetailAsync(1);

            result.AssociatedUser.Should().BeNull();
        }

        #endregion

        #region CreateAsync

        [Fact]
        public async Task CreateAsync_DuplicateRnc_ThrowsConflictAndDoesNotSave()
        {
            SetupExists(true, false);

            Func<Task> act = () => _service.CreateAsync(NewSaveDto(), "admin-id");

            var exception = await act.Should().ThrowAsync<ConflictException>();
            exception.Which.Message.Should().Contain(DuplicateRncMessage).And.NotContain(DuplicateEmailMessage);
            _commerces.Verify(
                r => r.AddAsync(It.IsAny<Commerce>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_DuplicateEmail_ThrowsConflict()
        {
            SetupExists(false, true);

            Func<Task> act = () => _service.CreateAsync(NewSaveDto(), "admin-id");

            var exception = await act.Should().ThrowAsync<ConflictException>();
            exception.Which.Message.Should().Contain(DuplicateEmailMessage).And.NotContain(DuplicateRncMessage);
        }

        [Fact]
        public async Task CreateAsync_DuplicateRncAndEmail_ReportsBoth()
        {
            SetupExists(true, true);

            Func<Task> act = () => _service.CreateAsync(NewSaveDto(), "admin-id");

            var exception = await act.Should().ThrowAsync<ConflictException>();
            exception.Which.Message.Should().Contain(DuplicateRncMessage).And.Contain(DuplicateEmailMessage);
        }

        [Fact]
        public async Task CreateAsync_ValidData_SavesActiveCommerceWithTrimmedFields()
        {
            SetupExists(false, false);
            Commerce? saved = null;
            _commerces
                .Setup(r => r.AddAsync(It.IsAny<Commerce>(), It.IsAny<CancellationToken>()))
                .Callback<Commerce, CancellationToken>((commerce, _) => saved = commerce)
                .Returns(Task.CompletedTask);
            _mapper
                .Setup(m => m.Map<CommerceDto>(It.IsAny<object>()))
                .Returns(new CommerceDto { Id = 5 });

            var dto = NewSaveDto();
            dto.Name = "  Tienda Nueva  ";
            dto.Rnc = " 101000001 ";

            var result = await _service.CreateAsync(dto, "admin-id");

            result.Id.Should().Be(5);
            saved.Should().NotBeNull();
            saved!.Name.Should().Be("Tienda Nueva");
            saved.Rnc.Should().Be("101000001");
            saved.IsActive.Should().BeTrue();
            saved.CreatedByUserId.Should().Be("admin-id");
            saved.UserId.Should().BeNull();
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task CreateAsync_NoResponsibleUser_Throws(string? createdByUserId)
        {
            Func<Task> act = () => _service.CreateAsync(NewSaveDto(), createdByUserId);

            await act.Should().ThrowAsync<InvalidOperationException>();
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }
        #endregion

        #region UpdateAsync

        [Fact]
        public async Task UpdateAsync_CommerceDoesNotExist_ThrowsNotFound()
        {
            SetupGetById(99, null);

            Func<Task> act = () => _service.UpdateAsync(99, NewSaveDto());

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(NotFoundMessage);
        }

        [Fact]
        public async Task UpdateAsync_RncBelongsToAnotherCommerce_ThrowsConflictAndDoesNotSave()
        {
            SetupGetById(1, NewCommerce());
            SetupExists(true, false);

            Func<Task> act = () => _service.UpdateAsync(1, NewSaveDto());

            await act.Should().ThrowAsync<ConflictException>().WithMessage(DuplicateRncMessage);
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task UpdateAsync_ValidData_UpdatesFieldsAndSaves()
        {
            var commerce = NewCommerce();
            SetupGetById(1, commerce);
            SetupExists(false, false);

            await _service.UpdateAsync(1, NewSaveDto());

            commerce.Name.Should().Be("Tiendesita Nueva");
            commerce.Email.Should().Be("nueva@tienda.com");
            commerce.Rnc.Should().Be("101000001");
            _commerces.Verify(r => r.UpdateAsync(commerce, It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_ValidData_DoesNotChangeStatusOrUser()
        {
            var commerce = NewCommerce(userId: "user-1", isActive: false);
            SetupGetById(1, commerce);
            SetupExists(false, false);

            await _service.UpdateAsync(1, NewSaveDto());

            commerce.IsActive.Should().BeFalse();
            commerce.UserId.Should().Be("user-1");
        }
        #endregion

        #region ChangeStatusAsync

        [Fact]
        public async Task ChangeStatusAsync_CommerceDoesNotExist_ThrowsNotFound()
        {
            SetupGetById(99, null);

            Func<Task> act = () => _service.ChangeStatusAsync(99, false, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(NotFoundMessage);
        }

        [Fact]
        public async Task ChangeStatusAsync_DeactivateCommerceWithUser_DeactivatesUserToo()
        {
            var commerce = NewCommerce(userId: "user-1");
            SetupGetById(1, commerce);

            await _service.ChangeStatusAsync(1, false, "admin-id");

            commerce.IsActive.Should().BeFalse();
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
            _apiUsers.Verify(u => u.SetStatusAsync("user-1", false, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ChangeStatusAsync_DeactivateCommerceWithoutUser_DoesNotTouchUsers()
        {
            var commerce = NewCommerce(userId: null);
            SetupGetById(1, commerce);

            await _service.ChangeStatusAsync(1, false, "admin-id");

            commerce.IsActive.Should().BeFalse();
            _apiUsers.Verify(
                u => u.SetStatusAsync(
                    It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ChangeStatusAsync_ReactivateCommerce_DoesNotReactivateItsUser()
        {
            var commerce = NewCommerce(userId: "user-1", isActive: false);
            SetupGetById(1, commerce);

            await _service.ChangeStatusAsync(1, true, "admin-id");            

            _apiUsers.Verify(
                u => u.SetStatusAsync(
                    "user-1", false, "admin-id", It.IsAny<CancellationToken>()),
                Times.Never);
        }
        #endregion

        #region Helpers by test & const messages
        private static Commerce NewCommerce(int id = 1, string? userId = null, bool isActive = true) => new()
        {
            Id = id,
            Name = "Tienda Demito",
            Email = "contacto@tiendademito.com",
            PhoneNumber = "8095551234",
            Rnc = "101999999",
            IsActive = isActive,
            CreatedByUserId = "admin-id",
            UserId = userId
        };
        private static SaveCommerceDto NewSaveDto() => new()
        {
            Name = "Tiendesita Nueva",
            Description = "Descripción",
            Email = "nueva@tienda.com",
            PhoneNumber = "8095550054",
            Rnc = "101000001"
        };
        private void SetupGetById(int id, Commerce? commerce) =>
            _commerces
                .Setup(r => r.GetByIdAsync(
                    id,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<Expression<Func<Commerce, object>>[]>()))
                .ReturnsAsync(commerce);
        private void SetupExists(params bool[] results)
        {
            var sequence = _commerces.SetupSequence(r => r.ExistsAsync(
                It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<CancellationToken>()));

            foreach (var result in results)
            {
                sequence.ReturnsAsync(result);
            }
        }

        private const string NotFoundMessage = "El comercio indicado no existe.";
        private const string DuplicateRncMessage = "Ya existe un comercio registrado con este RNC.";
        private const string DuplicateEmailMessage = "Ya existe un comercio registrado con este correo electrónico.";
        #endregion
    }
}