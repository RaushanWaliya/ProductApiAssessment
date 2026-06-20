using Moq;
using ProductApi.Application.DTOs;
using ProductApi.Application.Interfaces;
using ProductApi.Application.Services;
using ProductApi.Domain.Entities;
using ProductApi.Domain.Exceptions;

namespace ProductApi.Application.Tests;

public sealed class ProductServiceTests
{
    [Fact]
    public async Task CreateAsync_SetsAuditFieldsAndPersistsProduct()
    {
        var repository = new Mock<IProductRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(user => user.UserName).Returns("admin");
        repository.Setup(repo => repo.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((product, _) => product.Id = 10)
            .Returns(Task.CompletedTask);

        var service = new ProductService(repository.Object, unitOfWork.Object, currentUser.Object);

        var result = await service.CreateAsync(
            new CreateProductRequest("Keyboard", new[] { new CreateItemRequest(5) }),
            CancellationToken.None);

        Assert.Equal(10, result.Id);
        Assert.Equal("Keyboard", result.ProductName);
        Assert.Equal("admin", result.CreatedBy);
        Assert.Equal(5, result.TotalQuantity);
        repository.Verify(repo => repo.AddAsync(It.Is<Product>(product => product.ProductName == "Keyboard"), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WhenMissing_ThrowsNotFoundException()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(repo => repo.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var service = new ProductService(
            repository.Object,
            Mock.Of<IUnitOfWork>(),
            Mock.Of<ICurrentUser>());

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(99, CancellationToken.None));
    }
}
