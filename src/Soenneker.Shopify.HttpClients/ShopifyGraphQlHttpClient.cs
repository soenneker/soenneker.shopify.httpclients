using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Shopify.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Shopify.HttpClients;

/// <inheritdoc cref="IShopifyGraphQlHttpClient" />
public sealed class ShopifyGraphQlHttpClient : IShopifyGraphQlHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly string _cacheKey = CreateCacheKey();

    private const string _defaultApiVersion = "2026-07";

    public ShopifyGraphQlHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        string? url = _config["Shopify:ClientBaseUrl"];
        string? store = string.IsNullOrWhiteSpace(url) ? _config.GetStringStrict("Shopify:StoreName") : null;
        return _httpClientCache.Get(_cacheKey, (config: _config, url, store), static state =>
        {
            var apiKey = state.config.GetStringStrict("Shopify:AccessToken");

            return new HttpClientOptions
            {
                BaseAddress = state.store is null
                    ? new Uri(state.url!)
                    : new Uri($"https://{state.store}.myshopify.com/admin/api/{state.config["Shopify:ApiVersion"] ?? _defaultApiVersion}/graphql.json"),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    { "X-Shopify-Access-Token", apiKey },
                }
            };
        }, cancellationToken);
    }

    private static string CreateCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_cacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_cacheKey);
    }
}
