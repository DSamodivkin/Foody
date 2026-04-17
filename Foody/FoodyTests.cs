using Foody.Models;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;


namespace IdeaCenter
{
    [TestFixture]
    public class FoodyTests
    {
        private RestClient _client; 

        private static string foodId; 

        private const string baseUrl = "http://144.91.123.158:81";
        private const string staticToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiJjMjRkZDNkNS0xZTFiLTQ4MzgtODNhZi03MzY1NzgxOGFmNzEiLCJpYXQiOiIwNC8xNy8yMDI2IDA2OjQ5OjQzIiwiVXNlcklkIjoiZTFkODExOGUtOTVjYy00MjczLTc0YzMtMDhkZTc2OGU4Zjk3IiwiRW1haWwiOiJ0ZXN0VXNlckBleGFtcGxlLmNvbSIsIlVzZXJOYW1lIjoiVGVzdFVzZXI5OTkiLCJleHAiOjE3NzY0MzAxODMsImlzcyI6IkZvb2R5X0FwcF9Tb2Z0VW5pIiwiYXVkIjoiRm9vZHlfV2ViQVBJX1NvZnRVbmkifQ.bGt2J58G3sLrISEHjuecA7_39ebC_tjIdM0pjGdj0YE";
        private const string loginUsername = "TestUser999";
        private const string loginPassword = "123456";

        [OneTimeSetUp]

        public void Setup()
        {
            string jwtToken;

            if (!string.IsNullOrWhiteSpace(staticToken))  
            {
                jwtToken = staticToken; 
            }
            else
            {
                jwtToken = GetJwtToken(loginUsername, loginPassword); 
            }

            var options = new RestClientOptions(baseUrl) 
            {
                Authenticator = new JwtAuthenticator(jwtToken) 
            };

            this._client = new RestClient(options);
        }
                
        private string GetJwtToken(string username, string password)
        {
            var tempClient = new RestClient(baseUrl);
            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { username, password });

            var response = tempClient.Execute(request); 

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
                var token = content.GetProperty("token").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token not Found in th response.");
                }
                return token;
            }
            else
            {
                throw new InvalidOperationException($"Failed to authenticate. Status code: {response.StatusCode}, Response:{response.Content}");
            }

        }

        [Order(1)]
        [Test]

        public void CreateFood_WithRequiredFields_ReturnsSuccess()
        {
            var foodData = new FoodDTO
            {
                Name = "Apple",
                Description = "Fruit",
                Url = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(foodData);

            var response = this._client.Execute(request);
            var readyResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            if (readyResponse.FoodId != null)
            {
                foodId = readyResponse.FoodId;
            }

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(response.Content, Does.Contain("foodId"));
        }

        [Order(2)]
        [Test]

        public void EditTitle_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Food/Edit/{foodId}", Method.Patch);
            request.AddJsonBody( new[]
            {                 
                new
                {
                    path = "/name",
                    op = "replace",
                    value = "Green Apple"
                }
            });

            var response = this._client.Execute(request);
            var readyResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(readyResponse.Msg, Is.EqualTo("Successfully edited"));
        }

        [Order(3)]
        [Test]

        public void GetAllFoods_ShouldReturnSuccess()
        {
            var request = new RestRequest("/api/Food/All", Method.Get);

            var response = this._client.Execute(request);
            var responseItems = JsonSerializer.Deserialize<List<ApiResponseDTO>>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(responseItems, Is.Not.Null);   
            Assert.That(responseItems, Is.Not.Null);
            Assert.That(responseItems.Count, Is.GreaterThanOrEqualTo(1));

        }

        [Order(4)]
        [Test]

        public void DeleteFood_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Food/Delete/{foodId}", Method.Delete);

            var response = this._client.Execute(request);
            var readyResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(readyResponse.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Order(5)]
        [Test]

        public void CreateFood_withoutRequiredFields_ReturnsBadRequest()
        {
            var foodData = new FoodDTO
            {
                Name = "",
                Description = "",
                Url = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(foodData);

            var response = this._client.Execute(request);
         
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Order(6)]
        [Test]

        public void EditNonExistingFood_ShouldReturnNotFound()
        {
            string nonExistingFoodId = "non-existing-id";
            var request = new RestRequest($"/api/Food/Edit/{nonExistingFoodId}", Method.Patch);
            request.AddJsonBody(new[]
            {
                new
                {
                    path = "/name",
                    op = "replace",
                    value = "Non existing food"
                }
            });

            var response = this._client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

            var readyResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
            Assert.That(readyResponse.Msg, Is.EqualTo("No food revues..."));
        }

        [Order(7)]
        [Test]

        public void DeleteNonExistingFood_ShouldReturnNotFound()
        {
            string nonExistingFoodId = "12345";
            var request = new RestRequest($"/api/Food/Delete/{nonExistingFoodId}", Method.Delete);
            
            var response = this._client.Execute(request);
            
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

            var readyResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
            Assert.That(readyResponse.Msg, Is.EqualTo("Unable to delete this food revue!"));
        }


        [OneTimeTearDown]

        public void TearDown()
        {
            this._client.Dispose();
        }
    }
}
