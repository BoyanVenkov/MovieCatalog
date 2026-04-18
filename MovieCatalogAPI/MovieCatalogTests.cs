using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;

namespace MovieCatalogAPI.Tests
{
    public class MovieDto
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    public class ApiResponseDto
    {
        [JsonPropertyName("msg")]
        public string? Msg { get; set; }

        [JsonPropertyName("movie")]
        public MovieDto? Movie { get; set; }
    }

    [TestFixture]
    public class MovieCatalogTests
    {
        private RestClient _client;
        private static string _createdMovieId;

        [OneTimeSetUp]
        public void Setup()
        {
            var options = new RestClientOptions("http://144.91.123.158:5000/api");
            _client = new RestClient(options);

            var authRequest = new RestRequest("User/Authentication", Method.Post);
            authRequest.AddJsonBody(new
            {
                email = "boyanvenkov@abv.bg",
                password = "Boyan87"
            });

            var authResponse = _client.Execute(authRequest);

            var jsonDoc = JsonDocument.Parse(authResponse.Content);
            var token = jsonDoc.RootElement.GetProperty("accessToken").GetString();
            var authenticatedOptions = new RestClientOptions("http://144.91.123.158:5000/api")
            {
                Authenticator = new JwtAuthenticator(token)
            };
            _client = new RestClient(authenticatedOptions);
        }

        [Test, Order(1)]
        public void Test_CreateNewMovie_WithRequiredFields()
        {
            var request = new RestRequest("Movie/Create", Method.Post);
            request.AddJsonBody(new
            {
                title = "My Exam Movie",
                description = "Exam description"
            });

            var response = _client.Execute<ApiResponseDto>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data.Movie, Is.Not.Null);
            Assert.That(response.Data.Movie.Id, Is.Not.Null.And.Not.Empty);
            Assert.That(response.Data.Msg, Is.EqualTo("Movie created successfully!"));

            _createdMovieId = response.Data.Movie.Id;
        }

        [Test, Order(2)]
        public void Test_EditMovie()
        {
            var request = new RestRequest("Movie/Edit", Method.Put);
            request.AddQueryParameter("movieId", _createdMovieId);
            request.AddJsonBody(new
            {
                title = "My Edited Exam Movie",
                description = "Edited Exam description"
            });

            var response = _client.Execute<ApiResponseDto>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data.Msg, Is.EqualTo("Movie edited successfully!"));
        }

        [Test, Order(3)]
        public void Test_GetAllMovies()
        {
            var request = new RestRequest("Catalog/All", Method.Get);
            var response = _client.Execute<List<MovieDto>>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data, Is.Not.Null.And.Not.Empty);
        }

        [Test, Order(4)]
        public void Test_DeleteMovie()
        {
            var request = new RestRequest("Movie/Delete", Method.Delete);
            request.AddQueryParameter("movieId", _createdMovieId);

            var response = _client.Execute<ApiResponseDto>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data.Msg, Is.EqualTo("Movie deleted successfully!"));
        }

        [Test, Order(5)]
        public void Test_CreateMovie_WithoutRequiredFields()
        {
            var request = new RestRequest("Movie/Create", Method.Post);
            request.AddJsonBody(new
            {
                posterUrl = "http://example.com/poster.jpg"
            });

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public void Test_EditNonExistingMovie()
        {
            var request = new RestRequest("Movie/Edit", Method.Put);
            request.AddQueryParameter("movieId", "non-existent-id");
            request.AddJsonBody(new
            {
                title = "Title",
                description = "Description"
            });

            var response = _client.Execute<ApiResponseDto>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Data.Msg, Is.EqualTo("Unable to edit the movie! Check the movieId parameter or user verification!"));
        }

        [Test, Order(7)]
        public void Test_DeleteNonExistingMovie()
        {
            var request = new RestRequest("Movie/Delete", Method.Delete);
            request.AddQueryParameter("movieId", "non-existent-id");

            var response = _client.Execute<ApiResponseDto>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Data.Msg, Is.EqualTo("Unable to delete the movie! Check the movieId parameter or user verification!"));
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            _client?.Dispose();
        }
    }
}