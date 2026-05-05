using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Test.DTOs;

namespace Test.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VendorsController : ControllerBase
    {
        private readonly string _connectionString = string.Empty;
        public VendorsController(IConfiguration configuration)
        { 
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }
        [HttpGet("{code}")]
        public async Task<IActionResult> GetVendorProducts(string code) {

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            
            await using var vendorOfferCommand = new SqlCommand(@"SELECT Id, Amount, PricePerUnit FROM dbo.VendorProducts WHERE VendorCode = @Code",connection);
            vendorOfferCommand.Parameters.AddWithValue("@Code", code);
            await using var reader = await vendorOfferCommand.ExecuteReaderAsync();
            
            List<VendorOfferDto> vendorOfferDtos = new List<VendorOfferDto>();
            List<int> productIds = new List<int>();
            while (await reader.ReadAsync()) { 
                productIds.Add(reader.GetInt32(0));
                vendorOfferDtos.Add(new VendorOfferDto() {
                    Amount = reader.GetInt32(1),
                    PricePerUnit = reader.GetDecimal(2)
                });
            }

            await using var productCommand = new SqlCommand(@"SELECT p.Id,p.Name,p.Description,p.StrikerPrice, pt.Id,pt.Name,m.Id,m.Name 
                                                                    FROM dbo.Products p 
                                                                    JOIN dbo.ProductTypes pt ON p.ProductTypeId = pt.Id
                                                                    JOIN dbo.Maker m ON p.MakerId = m.Id
                                                                    WHERE p.Id = @Id", connection);
            
            List<ProductDto> productDtos = new List<ProductDto>();
            for (int i = 0; i < vendorOfferDtos.Count; i++)
            {
                   
                    productCommand.Parameters.AddWithValue("@Id", productIds[i]);
                    await using var productReader = await productCommand.ExecuteReaderAsync();
                    if (await productReader.ReadAsync()) { 
                       productDtos.Add(new ProductDto() {
                            Id = productReader.GetInt32(0),
                            Name = productReader.GetString(1),
                            Description = productReader.GetString(2),
                            StrikerPrice = productReader.GetDecimal(3),
                            ProductType = new ProductTypeDto() {
                                Id = productReader.GetInt32(4),
                                Name = productReader.GetString(5)
                            },
                            Maker = new MakerDto() {
                                Id = productReader.GetInt32(6),
                                Name = productReader.GetString(7)
                            },
                            VendorOffer = vendorOfferDtos[i]
                       });
                }
            }

            await using var vendorCommand = new SqlCommand(@"SELECT Name FROM dbo.Vendors WHERE Code = @Code", connection);
            vendorCommand.Parameters.AddWithValue("@Code", code);

            VendorDto vendorDto = new VendorDto();

            await using var vendorReader = await vendorCommand.ExecuteReaderAsync();
            if (await vendorReader.ReadAsync()) { 
                vendorDto.Code = code;
                vendorDto.Name = vendorReader.GetString(0);
            }

            VendorProductsDto vendorProductsDto = new VendorProductsDto() {
                Vendor = vendorDto,
                Products = productDtos
            };
            return Ok(vendorProductsDto);
        } 
    }
}
