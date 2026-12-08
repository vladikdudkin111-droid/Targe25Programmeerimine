using Microsoft.EntityFrameworkCore;
using System.IO.Pipelines;
using TARge25Shop.Core.Dto;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Core.Domain;
using TARge25Shop.Data;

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
                ModifiedAt = DateTime.Now,
            };

            //act
            var result = await Svc<IRealEstateServices>().Create(dto);

            //assert
            Assert.NotNull(result);
        }

        //testime detailAsync. Ei leia andmebaasist ülesse ankeeti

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

        
        [Fact]
        public async Task ShouldGet_GetByIdRealEstate_WhenReturnsEqual()
        {
            //arrange
            var first = await Svc<IRealEstateServices>().Create(MockRealEstateDataWithGuid());

            //act
            var realResult = await Svc<IRealEstateServices>().DetailAsync((Guid)first.Id);

            //assert
            Assert.NotNull(realResult);
            Assert.Equal(first.Id, realResult.Id);
        }

        [Fact]
        public async Task ShouldGetDataById_DeleteByIdRealEstate_WhenDeleteRealEstate()
        {
            //arrange
            //var first = await Svc<IRealEstateServices>().Create(MockRealEstateDataWitGuid());
            RealEstateDto dto = MockRealEstateData();

            //act
            var addRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var delete = await Svc<IRealEstateServices>().Delete((Guid)addRealEstate.Id);

            //assert         
            Assert.Equal(addRealEstate.Id, delete.Id);
        }

        //teha Delete testimine nr 2 ja Assert.NotEqual
        //ei kustuta valet ankeeti
        [Fact]
        public async Task ShouldNot_DeleteByWrongIdRealEstate_WhenDidNotDeleteRealEstate()
        {
            //arrange
            var first = await Svc<IRealEstateServices>().Create(MockRealEstateData());
            var second = await Svc<IRealEstateServices>().Create(MockRealEstateData());

            //act
            var delete = await Svc<IRealEstateServices>().Delete((Guid)second.Id);
            var details2 = await Svc<IRealEstateServices>().DetailAsync((Guid)second.Id);
            var details1 = await Svc<IRealEstateServices>().DetailAsync((Guid)first.Id);

            //assert
            //kontrollisime ega ei kustutanud esimest teise asemel
            Assert.NotEqual(first.Id, delete.Id);
            //tahame teada, kas ikka kustutas details2 ära
            Assert.Null(details2);
            //details1 ei tohtinud ära kustutada
            Assert.NotNull(details1);
        }

        //Create testimine, aga NULL väärtustega sisestada andmed
        //BuildingType ja Location tuleb korda teha
        [Fact]
        public async Task ShouldNot_AddNullRealEstate_WhenDidNotAddData()
        {
            //arrange, act

            var first = MockRealEstateWithNullData();

            await Assert.ThrowsAsync<DbUpdateException>(() => Svc<IRealEstateServices>().Create(first));
        }

        [Fact]
        public async Task Should_AddValidRealEstate_WhendataTypeIsValid()
        {
            //IsType kasutada. RoomNumber, Location ja CreatedAt
            //arrange
            RealEstateDto dto = MockRealEstateData();

            //act
            var result = await Svc<IRealEstateServices>().Create(dto);

            //assert
            Assert.NotNull(result);
            Assert.IsType<int>(result.RoomNumber);
            Assert.IsType<string>(result.Location);
            Assert.IsType<DateTime>(result.CreatedAt);
        }

        [Fact]
        public async Task Should_DeleteRelatedImages_WhenDeleteRealEstate()
        {
            //arrange
            var dto = MockRealEstateData();
            var created = await Svc<IRealEstateServices>().Create(dto);

            //lisate ankeedi DB ja alles siis lisanduvad pildid ankeedile juurde
            var db = Svc<TARge25ShopContext>();
            db.FileToDatabases.Add(new FileToDatabase
            {
                Id = Guid.NewGuid(),
                RealEstateId = created.Id,
                ImageTitle = "kitchen.jpg",
                ImageData = new byte[] { 1, 2, 3 }
            });
            db.FileToDatabases.Add(new FileToDatabase
            {
                Id = Guid.NewGuid(),
                RealEstateId = created.Id,
                ImageTitle = "livingroom.jpg",
                ImageData = new byte[] { 1, 2, 3 }
            });
            await db.SaveChangesAsync();

            //act
            //kustutame ankeedi koos piltidega ära
            await Svc<IRealEstateServices>().Delete((Guid)created.Id);

            //Assert kontrollib, kas see on ära kustutatud
            var leftovers = db.FileToDatabases.Where(x => x.RealEstateId == (Guid)created.Id).ToList();

            Assert.Empty(leftovers);
        }

        [Theory]
        [InlineData(55.3, 2, "Tallinn", "Appartment")]
        [InlineData(120.0, 4, "Tartu", "House")]
        public async Task Should_CreateRealEstate_WithProvidevalues(double area, int roomNumber, string location, string buildingType)
        {
            var dto = new RealEstateDto
            {
                Area =  area,
                RoomNumber = roomNumber,
                Location = location,
                BuildingType = buildingType
            };

            //act
            var result = await Svc<IRealEstateServices>().Create(dto);

            //assert
            Assert.NotNull(result);
            Assert.Equal(area, result.Area);
            Assert.Equal(roomNumber, result.RoomNumber);
            Assert.Equal(buildingType, result.BuildingType);
            Assert.InRange(result.RoomNumber, 1, 20);
        }


        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Should_ReturnRealEstate_WhenSearchById(bool objectExists)
        {
            //arrange
            Guid id;

            if (objectExists)
            {
                var created = await Svc<IRealEstateServices>().Create(
                    new RealEstateDto
                    {
                        Area = 75.0,
                        RoomNumber = 3,
                        Location = "Asd",
                        BuildingType = "House"
                    });

                id = (Guid)created.Id;
            }
            else
            {
                id = Guid.NewGuid();
            }

            //act
            var result = await Svc<IRealEstateServices>().DetailAsync(id);

            //asert
            //if ja else tehe
            if (objectExists)
            {
                Assert.NotNull(result);
                Assert.Equal(id, result.Id);
            }
            else
            {
                Assert.Null(result);
            }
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

        private RealEstateDto MockRealEstateDataWithGuid()
        {
            return new RealEstateDto
            {
                Id = Guid.Parse("bfb2060d-b6cf-454d-9721-9c7ea2240d79"),
                Area = 199.0,
                Location = "Guid Location",
                RoomNumber = 5,
                BuildingType = "Guid",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };
        }

        private RealEstateDto MockRealEstateWithNullData()
        {
            return new RealEstateDto
            {
                Area = null,
                Location = null,
                RoomNumber = 0,
                BuildingType = null,
                CreatedAt = null,
                ModifiedAt = null
            };
        }
    }
}
