using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace FreeLLM.Api.Tests;

/// <summary>
/// Simple test to verify API functionality
/// </summary>
public static class SimpleTest
{
    public static async Task Main()
    {
        var httpClient = new HttpClient { BaseAddress = new Uri("http://localhost:5239") };
        var passed = 0;
        var failed = 0;

        // Test health endpoint
        try
        {
            var response = await httpClient.GetAsync("/api/health");
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("✓ Health endpoint test passed");
                passed++;
            }
            else
            {
                Console.WriteLine("✗ Health endpoint test failed");
                failed++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Health endpoint test failed: {ex.Message}");
            failed++;
        }

        // Test models endpoint
        try
        {
            var response = await httpClient.GetAsync("/api/models");
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("✓ Models endpoint test passed");
                passed++;
            }
            else
            {
                Console.WriteLine("✗ Models endpoint test failed");
                failed++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Models endpoint test failed: {ex.Message}");
            failed++;
        }

        // Test process status endpoint
        try
        {
            var response = await httpClient.GetAsync("/api/process");
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("✓ Process status endpoint test passed");
                passed++;
            }
            else
            {
                Console.WriteLine("✗ Process status endpoint test failed");
                failed++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Process status endpoint test failed: {ex.Message}");
            failed++;
        }

        Console.WriteLine($"\nTests completed: {passed} passed, {failed} failed");
        Environment.Exit(failed > 0 ? 1 : 0);
    }
}
