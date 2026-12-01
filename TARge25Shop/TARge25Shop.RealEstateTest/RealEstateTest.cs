using System;
using System.Threading.Tasks;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using Xunit;

namespace TARge25Shop.RealEstateTest
{
    public class RealEstateTest : TestBase
    {
        [Fact]
        public async Task ShouldNot_AddEmptyRealEstate_WhenReturnResult()
        {
            //arrange
            RealEstateDto dto = new()
            {
                Area = 120.5,
                Location = "Test location",
                RoomNumber = 1,
                BuildingType = "House",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };

            //act
            var result = await Svc<IRealEstateServices>().Create(dto);

            //assert
            Assert.NotNull(result);
        }

        [Fact]
        public async Task ShouldNot_GetByIdRealEstate_WhenReturnsNotEqual()
        {
            //arrange
            var first = await Svc<IRealEstateServices>().Create(MockRealEstateData());
            var second = await Svc<IRealEstateServices>().Create(MockRealEstateData());

            //act
            var realResult = await Svc<IRealEstateServices>().DetailAsync((Guid)second.Id);

            //assert
            Assert.NotNull(realResult);
            Assert.NotEqual(first.Id, realResult.Id);
        }

        // detailAsync testida ja kasutada Assert.Equal
        [Fact]
        public async Task Should_GetByIdRealEstate_WhenReturnsEqual()
        {
            //arrange
            var service = Svc<IRealEstateServices>();
            var created = await service.Create(MockRealEstateData());

            //act
            var realResult = await service.DetailAsync((Guid)created.Id);

            //assert
            Assert.NotNull(realResult);
            Assert.Equal(created.Id, realResult.Id);
        }

        // Kontrollib, et Delete kustutab õige kirje ja tagastab selle.
        [Fact]
        public async Task Should_DeleteRealEstate_WhenIdMatches()
        {
            //arrange
            var service = Svc<IRealEstateServices>();
            var created = await service.Create(MockRealEstateData());

            Assert.NotNull(created.Id);
            Guid id = created.Id.Value;

            //act
            var deleted = await service.Delete(id);

            //assert
            Assert.NotNull(deleted);
            Assert.Equal(id, deleted.Id);

            var resultAfterDelete = await service.DetailAsync(id);
            Assert.Null(resultAfterDelete);
        }

        private RealEstateDto MockRealEstateData()
        {
            return new RealEstateDto
            {
                Area = 150.0,
                Location = "Sample Location",
                RoomNumber = 1,
                BuildingType = "House",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };
        }
    }
}