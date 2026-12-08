using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace FaweysBankingApp.Integration.Tests.Services
{
    public class UserTokenServiceTests
    {
        private readonly string _databaseName = TestDatabases.NewName();
        private IdentityContext NewContext() => TestDatabases.CreateIdentityContext(_databaseName);

        #region CreateAsync

        [Fact]
        public async Task CreateAsync_StoresOnlyTheHashOfTheReturnedToken()
        {
            var rawToken = await CreateTokenAsync(TokenType.Activation, userId: "user-1");

            await using var context = NewContext();
            var stored = await context.Set<UserToken>().SingleAsync();
            stored.Token.Should().Be(Hash(rawToken));
            stored.Token.Should().NotBe(rawToken);
            stored.UserId.Should().Be("user-1");
            stored.Type.Should().Be(TokenType.Activation);
            stored.IsUsed.Should().BeFalse();
            stored.ExpiresAt.Should().BeNull();
        }

        [Fact]
        public async Task CreateAsync_WithLifetime_SetsTheExpiration()
        {
            await CreateTokenAsync(TokenType.PasswordReset, TimeSpan.FromMinutes(30));

            await using var context = NewContext();
            var stored = await context.Set<UserToken>().SingleAsync();
            stored.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(30), TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task CreateAsync_Twice_ProducesDifferentTokens()
        {
            var first = await CreateTokenAsync();
            var second = await CreateTokenAsync();

            first.Should().NotBe(second);
            first.Should().NotBeNullOrWhiteSpace();
        }
        #endregion

        #region ValidateAsync

        [Fact]
        public async Task ValidateAsync_ValidToken_ReturnsValidWithUserAndTokenIds()
        {
            var rawToken = await CreateTokenAsync(TokenType.Activation, userId: "user-1");

            var result = await ValidateAsync(rawToken, TokenType.Activation);

            result.Status.Should().Be(TokenValidationStatus.Valid);
            result.UserId.Should().Be("user-1");
            result.TokenId.Should().NotBeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task ValidateAsync_EmptyToken_IsInvalid(string? rawToken)
        {
            var result = await ValidateAsync(rawToken!, TokenType.Activation);

            result.Status.Should().Be(TokenValidationStatus.Invalid);
        }

        [Fact]
        public async Task ValidateAsync_UnknownToken_IsInvalid()
        {
            await CreateTokenAsync();

            var result = await ValidateAsync("token-inventado", TokenType.Activation);

            result.Status.Should().Be(TokenValidationStatus.Invalid);
            result.UserId.Should().BeNull();
        }

        [Fact]
        public async Task ValidateAsync_TokenOfAnotherType_IsInvalid()
        {
            var rawToken = await CreateTokenAsync(TokenType.Activation);

            var result = await ValidateAsync(rawToken, TokenType.PasswordReset);

            result.Status.Should().Be(TokenValidationStatus.Invalid);
        }

        [Fact]
        public async Task ValidateAsync_UsedToken_IsUsed()
        {
            var rawToken = await CreateTokenAsync();
            var tokenId = (await ValidateAsync(rawToken, TokenType.Activation)).TokenId!.Value;
            await using (var context = NewContext())
            {
                await new UserTokenService(context).MarkAsUsedAsync(tokenId);
            }

            var result = await ValidateAsync(rawToken, TokenType.Activation);

            result.Status.Should().Be(TokenValidationStatus.Used);
            result.UserId.Should().Be("user-1");
        }

        [Fact]
        public async Task ValidateAsync_ExpiredToken_IsExpired()
        {
            var rawToken = await CreateTokenAsync(TokenType.PasswordReset, TimeSpan.FromMinutes(-1));

            var result = await ValidateAsync(rawToken, TokenType.PasswordReset);

            result.Status.Should().Be(TokenValidationStatus.Expired);
            result.UserId.Should().Be("user-1");
        }

        [Fact]
        public async Task ValidateAsync_UsedAndExpiredToken_ReportsUsedFirst()
        {
            var rawToken = await CreateTokenAsync(TokenType.PasswordReset, TimeSpan.FromMinutes(-1));
            var tokenId = (await ValidateAsync(rawToken, TokenType.PasswordReset)).TokenId!.Value;
            await using (var context = NewContext())
            {
                await new UserTokenService(context).MarkAsUsedAsync(tokenId);
            }

            var result = await ValidateAsync(rawToken, TokenType.PasswordReset);

            result.Status.Should().Be(TokenValidationStatus.Used);
        }

        [Fact]
        public async Task ValidateAsync_TokenWithoutExpiration_NeverExpires()
        {
            var rawToken = await CreateTokenAsync(TokenType.Activation, lifetime: null);

            var result = await ValidateAsync(rawToken, TokenType.Activation);

            result.Status.Should().Be(TokenValidationStatus.Valid);
        }
        #endregion 

        #region MarkAsUsedAsync 

        [Fact]
        public async Task MarkAsUsedAsync_ExistingToken_SetsIsUsed()
        {
            var rawToken = await CreateTokenAsync();
            var tokenId = (await ValidateAsync(rawToken, TokenType.Activation)).TokenId!.Value;

            await using (var context = NewContext())
            {
                await new UserTokenService(context).MarkAsUsedAsync(tokenId);
            }

            await using var verifyContext = NewContext();
            (await verifyContext.Set<UserToken>().SingleAsync()).IsUsed.Should().BeTrue();
        }

        [Fact]
        public async Task MarkAsUsedAsync_UnknownToken_Throws()
        {
            await using var context = NewContext();

            Func<Task> act = () => new UserTokenService(context).MarkAsUsedAsync(999);

            await act.Should().ThrowAsync<InvalidOperationException>();
        }
        #endregion

        #region  Test Data Helpers
        private static string Hash(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

        private async Task<string> CreateTokenAsync(TokenType type = TokenType.Activation, TimeSpan? lifetime = null, string userId = "user-1")
        {
            await using var context = NewContext();
            return await new UserTokenService(context).CreateAsync(userId, type, lifetime);
        }

        private async Task<TokenValidationResultDto> ValidateAsync(string rawToken, TokenType type)
        {
            await using var context = NewContext();
            return await new UserTokenService(context).ValidateAsync(rawToken, type);
        }
        #endregion
    }
}