using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Util.Models;
using System.Collections.Generic;

public class BookApiClient
{
    private readonly HttpClient _httpClient;

    public BookApiClient(string baseUrl)
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
    }

    public async Task<string> GetBooksAsync()
    {
        HttpResponseMessage response = await _httpClient.GetAsync("http://localhost:9001/api/book");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> GetBookAsync(string bookId)
    {
        HttpResponseMessage response = await _httpClient.GetAsync($"http://localhost:9001/api/book/{bookId}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> CreateBookAsync(object book)
    {
        string bookJson = JsonConvert.SerializeObject(book);
        HttpContent content = new StringContent(bookJson, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost:9001/api/book")
        {
            Content = content
        };

        Console.WriteLine("Post to: " + _httpClient.BaseAddress + "books");
        Console.WriteLine("Payload: " + bookJson);

        HttpResponseMessage response = await _httpClient.SendAsync(request);

        Console.WriteLine("HTTP response: " + (int)response.StatusCode + " " + response.ReasonPhrase);
        if (!response.IsSuccessStatusCode)
        {
            string errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine("Error: " + errorContent);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> UpdateBookAsync(Guid bookId, Book book)
    {
        string bookJson = JsonConvert.SerializeObject(book);
        HttpContent content = new StringContent(bookJson, Encoding.UTF8, "application/json");
        HttpResponseMessage response = await _httpClient.PutAsync($"http://localhost:9001/api/book/sync{book}", content);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<bool> DeleteBookAsync(Guid bookId)
    {
        HttpResponseMessage response = await _httpClient.DeleteAsync($"http://localhost:9001/api/book/sync{bookId}");
        return response.IsSuccessStatusCode;
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        var apiClient = new BookApiClient("http://example.com/api/");
        int choice;

        do
        {
            Console.Clear();
            DisplayMenu();
            while (!int.TryParse(Console.ReadLine(), out choice))
            {
                Console.WriteLine("Enter a valid number!");
                Console.Clear();
                DisplayMenu();
            }

            try
            {
                await ProcessChoice(choice, apiClient);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error appeared: {ex.Message}");
            }

            if (choice != 0)
            {
                Console.WriteLine("\nEnter any key to continue...");
                Console.ReadKey();
                Console.Clear();
            }

        } while (choice != 0);
    }

    static void DisplayMenu()
    {
        Console.WriteLine("\n=== Principal menu ===");
        Console.WriteLine("1. Get all books");
        Console.WriteLine("2. Get book by ID");
        Console.WriteLine("3. Add new book");
        Console.WriteLine("4. Update book");
        Console.WriteLine("5. Delete book");
        Console.WriteLine("0. Exit");
        Console.Write("\nEnter choice: ");
    }

    static async Task ProcessChoice(int choice, BookApiClient apiClient)
    {
        switch (choice)
        {
            case 1:
                string booksJson = await apiClient.GetBooksAsync();
                // Parsează string-ul JSON într-o listă de Book
                var bookList = JsonConvert.DeserializeObject<List<Book>>(booksJson);
                // Serializare cu indentare pentru afișare mai frumoasă
                string prettyBooks = JsonConvert.SerializeObject(bookList, Formatting.Indented);
                Console.WriteLine("All books:");
                Console.WriteLine(prettyBooks);
                break;

            case 2:
                Console.Write("Enter book Id: ");
                string bookId = Console.ReadLine();
                string singleBookJson = await apiClient.GetBookAsync(bookId);
                var singleBook = JsonConvert.DeserializeObject<Book>(singleBookJson);
                string prettySingleBook = JsonConvert.SerializeObject(singleBook, Formatting.Indented);
                Console.WriteLine("Found book:");
                Console.WriteLine(prettySingleBook);
                break;

            case 3:
                var newBook = new Book
                {
                    Title = "123434",
                    Author = "F. Scott Fitzgerald",
                    Topics = new List<string> { " Literature", "American Fiction", "Romance" },
                    Price = 19,
                    Description = "A story of decadence and excess, Gatsby explores the American Dream in the Jazz Age of the 1920s."
                };
                string createdBookResponse = await apiClient.CreateBookAsync(newBook);
                var createdBook = JsonConvert.DeserializeObject<Book>(createdBookResponse);
                string prettyCreatedBook = JsonConvert.SerializeObject(createdBook, Formatting.Indented);
                Console.WriteLine("Created book:");
                Console.WriteLine(prettyCreatedBook);
                break;

            case 4:
                Console.Write("Enter the ID of the book to update: ");
                string updateId = Console.ReadLine();

                if (!Guid.TryParse(updateId, out Guid bookID))
                {
                    Console.WriteLine("The entered ID is invalid!");
                    return;
                }

                Console.WriteLine("Enter the updated details:");
                Console.Write("Title: ");
                string updatedTitle = Console.ReadLine();
                Console.Write("Author: ");
                string updatedAuthor = Console.ReadLine();
                Console.Write("Price: ");
                decimal updatedPrice = decimal.Parse(Console.ReadLine());
                Console.Write("Description: ");
                string updatedDescription = Console.ReadLine();
                Console.Write("Topics (comma-separated): ");
                var updatedTopics = Console.ReadLine().Split(',');

                var updatedBook = new Book
                {
                    Id = bookID,
                    Title = updatedTitle,
                    Author = updatedAuthor,
                    Topics = new List<string>(updatedTopics),
                    Price = updatedPrice,
                    Description = updatedDescription
                };
                string updatedBookResponse = await apiClient.UpdateBookAsync(bookID, updatedBook);
                var updatedBookObj = JsonConvert.DeserializeObject<Book>(updatedBookResponse);
                string prettyUpdatedBook = JsonConvert.SerializeObject(updatedBookObj, Formatting.Indented);
                Console.WriteLine("Updated book:");
                Console.WriteLine(prettyUpdatedBook);
                break;

            case 5:
                Console.Write("Enter the ID of the book to delete: ");
                string deleteId = Console.ReadLine();

                if (!Guid.TryParse(deleteId, out Guid wantedBookId))
                {
                    Console.WriteLine("The entered ID is invalid!");
                    return;
                }

                bool deleteBookResponse = await apiClient.DeleteBookAsync(wantedBookId);
                Console.WriteLine("Book deleted: " + deleteBookResponse);
                break;

            case 0:
                Console.WriteLine("Goodbye!");
                break;

            default:
                Console.WriteLine("Invalid option!");
                break;
        }
    }
}
