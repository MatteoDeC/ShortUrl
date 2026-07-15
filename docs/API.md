# API Documentation

## Base URL

- **Local Development**: `https://localhost:8080`
- **Docker**: `http://localhost:8080`

## Authentication

Currently, no authentication is required. Rate limiting is applied per IP address.

## Rate Limiting

- **Limit**: 10 requests per minute per IP address
- **Response on limit exceeded**: HTTP 429 Too Many Requests

```json
{
  "error": "Too many requests",
  "retryAfter": 42.5
}
```

## Common Response Format

All API responses follow this structure:

```json
{
  "success": true,
  "data": { ... },
  "error": null,
  "errors": null,
  "timestamp": "2026-01-01T12:00:00Z"
}
```

### Error Response

```json
{
  "success": false,
  "data": null,
  "error": "Error message",
  "errors": {
    "fieldName": ["Validation error 1", "Validation error 2"]
  },
  "timestamp": "2026-01-01T12:00:00Z"
}
```

## Endpoints

### 1. Create Short URL

Creates a new shortened URL.

**Endpoint**: `POST /api/shorten`

**Request Body**:
```json
{
  "originalUrl": "https://example.com/very/long/url/path",
  "customAlias": "mylink",
  "expiresInDays": 30
}
```

**Request Fields**:
| Field         | Type    | Required | Description                                               |
| ------------- | ------- | -------- | --------------------------------------------------------- |
| originalUrl   | string  | Yes      | The URL to shorten (max 2048 chars)                       |
| customAlias   | string  | No       | Custom short code (3-50 chars, alphanumeric with - and _) |
| expiresInDays | integer | No       | Days until expiration (1-3650, null = never expires)      |

**Success Response** (201 Created):
```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "shortCode": "mylink",
    "shortUrl": "https://localhost:8080/mylink",
    "originalUrl": "https://example.com/very/long/url/path",
    "customAlias": "mylink",
    "createdAt": "2026-01-01T12:00:00Z",
    "expiresAt": "2026-01-31T12:00:00Z",
    "isActive": true,
    "clickCount": 0
  },
  "timestamp": "2026-01-01T12:00:00Z"
}
```

**Error Responses**:

400 Bad Request - Invalid URL:
```json
{
  "success": false,
  "error": "Validation failed",
  "errors": {
    "originalUrl": ["URL must be a valid HTTP or HTTPS URL"]
  }
}
```

400 Bad Request - Custom alias already taken:
```json
{
  "success": false,
  "error": "Custom alias 'mylink' is already taken"
}
```

**cURL Example**:
```bash
curl -X POST https://localhost:8080/api/shorten \
  -H "Content-Type: application/json" \
  -d '{
    "originalUrl": "https://example.com/long-url",
    "customAlias": "mylink",
    "expiresInDays": 7
  }'
```

---

### 2. Redirect to Original URL

Redirects to the original URL and increments click counter.

**Endpoint**: `GET /{shortCode}`

**Parameters**:
| Parameter | Type   | Required | Description               |
| --------- | ------ | -------- | ------------------------- |
| shortCode | string | Yes      | The short code to resolve |

**Success Response** (302 Found):
- **Location Header**: Original URL
- Browser automatically redirects

**Error Responses**:

404 Not Found - Short code doesn't exist:
```json
{
  "status": 404,
  "title": "URL Not Found",
  "detail": "URL with short code 'abc123' not found"
}
```

410 Gone - URL has expired:
```json
{
  "status": 410,
  "title": "URL Expired",
  "detail": "URL with short code 'abc123' has expired"
}
```

410 Gone - URL is inactive:
```json
{
  "status": 410,
  "title": "URL Inactive",
  "detail": "URL with short code 'abc123' is no longer active"
}
```

**cURL Example**:
```bash
# Follow redirect
curl -L https://localhost:8080/mylink

# Don't follow redirect (see headers)
curl -I https://localhost:8080/mylink
```

---

### 3. Get URL Information

Retrieves information about a shortened URL without redirecting.

**Endpoint**: `GET /api/urls/{shortCode}`

**Parameters**:
| Parameter | Type   | Required | Description             |
| --------- | ------ | -------- | ----------------------- |
| shortCode | string | Yes      | The short code to query |

**Success Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "shortCode": "mylink",
    "shortUrl": "https://localhost:8080/mylink",
    "originalUrl": "https://example.com/very/long/url/path",
    "customAlias": "mylink",
    "createdAt": "2026-01-01T12:00:00Z",
    "expiresAt": "2026-01-31T12:00:00Z",
    "isActive": true,
    "clickCount": 42
  }
}
```

**Error Response** (404 Not Found):
```json
{
  "success": false,
  "error": "URL with short code 'abc123' not found"
}
```

**cURL Example**:
```bash
curl https://localhost:8080/api/urls/mylink
```

---

### 4. Get URL Statistics

Retrieves detailed statistics for a shortened URL.

**Endpoint**: `GET /api/urls/{shortCode}/stats`

**Parameters**:
| Parameter | Type   | Required | Description             |
| --------- | ------ | -------- | ----------------------- |
| shortCode | string | Yes      | The short code to query |

**Success Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "shortCode": "mylink",
    "originalUrl": "https://example.com/very/long/url/path",
    "clickCount": 42,
    "createdAt": "2026-01-01T12:00:00Z",
    "lastAccessedAt": "2026-01-01T14:30:00Z",
    "daysSinceCreation": 5,
    "averageClicksPerDay": 8.4,
    "isExpired": false,
    "expiresAt": "2026-01-31T12:00:00Z"
  }
}
```

**Response Fields**:
| Field               | Type     | Description                                    |
| ------------------- | -------- | ---------------------------------------------- |
| shortCode           | string   | The short code                                 |
| originalUrl         | string   | The original URL                               |
| clickCount          | integer  | Total number of clicks                         |
| createdAt           | datetime | When the URL was created                       |
| lastAccessedAt      | datetime | Last time the URL was accessed (null if never) |
| daysSinceCreation   | integer  | Days since creation                            |
| averageClicksPerDay | number   | Average clicks per day                         |
| isExpired           | boolean  | Whether the URL has expired                    |
| expiresAt           | datetime | Expiration date (null if never expires)        |

**Error Response** (404 Not Found):
```json
{
  "success": false,
  "error": "URL with short code 'abc123' not found"
}
```

**cURL Example**:
```bash
curl https://localhost:8080/api/urls/mylink/stats
```

---

### 5. Delete Short URL

Soft deletes a shortened URL (marks as inactive).

**Endpoint**: `DELETE /api/urls/{shortCode}`

**Parameters**:
| Parameter | Type   | Required | Description              |
| --------- | ------ | -------- | ------------------------ |
| shortCode | string | Yes      | The short code to delete |

**Success Response** (204 No Content):
- Empty response body
- URL is marked as inactive

**Error Response** (404 Not Found):
```json
{
  "success": false,
  "error": "URL with short code 'abc123' not found"
}
```

**cURL Example**:
```bash
curl -X DELETE https://localhost:8080/api/urls/mylink
```

---

### 6. List URLs

Retrieves a paginated list of URLs with optional filtering and sorting.

**Endpoint**: `GET /api/urls`

**Query Parameters**:
| Parameter  | Type    | Required | Default   | Description                                                   |
| ---------- | ------- | -------- | --------- | ------------------------------------------------------------- |
| page       | integer | No       | 1         | Page number (min: 1)                                          |
| pageSize   | integer | No       | 10        | Items per page (1-100)                                        |
| isActive   | boolean | No       | null      | Filter by active status                                       |
| isExpired  | boolean | No       | null      | Filter by expiration status                                   |
| searchTerm | string  | No       | null      | Search in URL or short code (max 100 chars)                   |
| sortBy     | string  | No       | CreatedAt | Sort field (CreatedAt, ClickCount, ShortCode, LastAccessedAt) |
| ascending  | boolean | No       | false     | Sort direction                                                |

**Success Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
        "shortCode": "abc123",
        "shortUrl": "https://localhost:8080/abc123",
        "originalUrl": "https://example.com/page1",
        "customAlias": null,
        "createdAt": "2026-01-01T12:00:00Z",
        "expiresAt": null,
        "isActive": true,
        "clickCount": 10
      },
      {
        "id": "4gb96g75-6828-5673-c4gd-3d074g77bgb7",
        "shortCode": "xyz789",
        "shortUrl": "https://localhost:8080/xyz789",
        "originalUrl": "https://example.com/page2",
        "customAlias": "mylink",
        "createdAt": "2026-01-02T08:30:00Z",
        "expiresAt": "2026-02-01T08:30:00Z",
        "isActive": true,
        "clickCount": 5
      }
    ],
    "page": 1,
    "pageSize": 10,
    "totalCount": 25,
    "totalPages": 3,
    "hasNextPage": true,
    "hasPreviousPage": false
  }
}
```

**Error Response** (400 Bad Request):
```json
{
  "success": false,
  "error": "Validation failed",
  "errors": {
    "page": ["Page must be greater than 0"],
    "pageSize": ["Page size cannot exceed 100"]
  }
}
```

**cURL Examples**:

Basic listing:
```bash
curl "https://localhost:8080/api/urls?page=1&pageSize=10"
```

Filter active URLs:
```bash
curl "https://localhost:8080/api/urls?page=1&pageSize=20&isActive=true"
```

Search and sort:
```bash
curl "https://localhost:8080/api/urls?page=1&pageSize=10&searchTerm=example&sortBy=ClickCount&ascending=false"
```

Filter expired URLs:
```bash
curl "https://localhost:8080/api/urls?page=1&pageSize=50&isExpired=true"
```

---

### 7. Update Short URL Expiration

Updates the expiration date of an existing short URL.

**Endpoint**: `PATCH /api/urls/{shortCode}`

**Request Body**:
```json
{
  "expiresInDays": 60
}
```

**Success Response** (200 OK): same shape as [Get URL Information](#3-get-url-information).

**Error Responses**: `404 Not Found` if the short code does not exist, `400`/validation problem for an out-of-range value.

**cURL Example**:
```bash
curl -X PATCH https://localhost:8080/api/urls/mylink \
  -H "Content-Type: application/json" \
  -d '{"expiresInDays": 60}'
```

---

### 8. Generate QR Code

Generates a QR code image encoding the short URL.

**Endpoint**: `GET /api/urls/{shortCode}/qr`

**Query Parameters**:
| Parameter | Type    | Required | Default | Description                                            |
| --------- | ------- | -------- | ------- | ------------------------------------------------------ |
| size      | integer | No       | 300     | QR code pixel size                                     |
| format    | string  | No       | json    | `json` returns base64 PNG; `png` returns raw PNG bytes |

**Success Response** (200 OK, `format` omitted or `json`):
```json
{
  "success": true,
  "data": {
    "shortCode": "mylink",
    "shortUrl": "https://localhost:8080/mylink",
    "qrCodeBase64": "iVBORw0KGgoAAAANSUhEUgAA...",
    "mimeType": "image/png"
  }
}
```

With `?format=png` the response is the raw `image/png` content instead of JSON.

**cURL Example**:
```bash
curl "https://localhost:8080/api/urls/mylink/qr?format=png" --output mylink-qr.png
```

---

### 9. Click Analytics Timeline

Returns aggregated click analytics for a short URL, including a daily timeline, bot-traffic ratio, and top referrers.

**Endpoint**: `GET /api/urls/{shortCode}/analytics`

**Query Parameters**:
| Parameter | Type    | Required | Default | Description                          |
| --------- | ------- | -------- | ------- | ------------------------------------ |
| days      | integer | No       | 30      | Number of trailing days to aggregate |

**Success Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "shortCode": "mylink",
    "totalClicks": 42,
    "botClicks": 3,
    "timeline": [
      { "date": "2026-01-01", "clicks": 5 }
    ],
    "topReferrers": [
      { "referrer": "https://twitter.com", "count": 12 }
    ]
  }
}
```

**cURL Example**:
```bash
curl "https://localhost:8080/api/urls/mylink/analytics?days=7"
```

---

### 10. Admin - Export URLs

Exports all short URLs as JSON or CSV. **Disabled by default** - requires `AdminApi:Enabled=true` and a configured `AdminApi:ApiKey`. See [DEPLOYMENT.md](DEPLOYMENT.md#admin-api) for configuration.

**Endpoint**: `GET /api/admin/export`

**Headers**: `X-Api-Key: <configured key>` (required)

**Query Parameters**:
| Parameter | Type   | Required | Default | Description     |
| --------- | ------ | -------- | ------- | --------------- |
| format    | string | No       | json    | `json` or `csv` |

**Responses**: `200 OK` with data, `401 Unauthorized` (missing/invalid key), `403 Forbidden` (admin API disabled).

**cURL Example**:
```bash
curl -H "X-Api-Key: <key>" "https://localhost:8080/api/admin/export?format=csv" --output export.csv
```

---

### 11. Admin - Bulk Delete

Soft-deletes multiple short URLs in a single request. Same authentication requirements as the export endpoint.

**Endpoint**: `POST /api/admin/urls/bulk-delete`

**Headers**: `X-Api-Key: <configured key>` (required)

**Request Body**:
```json
{
  "shortCodes": ["mylink", "other-code"]
}
```

**Success Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "succeeded": ["mylink"],
    "failed": ["other-code"]
  }
}
```

**cURL Example**:
```bash
curl -X POST -H "X-Api-Key: <key>" -H "Content-Type: application/json" \
  -d '{"shortCodes":["mylink","other-code"]}' \
  https://localhost:8080/api/admin/urls/bulk-delete
```

---

### 12. Health Check

Returns the health status of the application.

**Endpoint**: `GET /health`

**Success Response** (200 OK):
```
Healthy
```

**Error Response** (503 Service Unavailable):
```
Unhealthy
```

**cURL Example**:
```bash
curl https://localhost:8080/health
```

---

### 13. Prometheus Metrics

Exposes Prometheus-compatible metrics (HTTP request counters, duration histograms, in-flight request gauges). Not authenticated by default - restrict network access in production, or set `Metrics:RequireApiKey=true` to require the same `X-Api-Key` header as the Admin API.

**Endpoint**: `GET /metrics`

**cURL Example**:
```bash
curl https://localhost:8080/metrics

# With Metrics:RequireApiKey=true
curl -H "X-Api-Key: <key>" https://localhost:8080/metrics
```

---

## HTTP Status Codes

| Code                      | Description                              |
| ------------------------- | ---------------------------------------- |
| 200 OK                    | Request successful                       |
| 201 Created               | Resource created successfully            |
| 204 No Content            | Request successful, no content to return |
| 302 Found                 | Temporary redirect                       |
| 400 Bad Request           | Invalid request data                     |
| 401 Unauthorized          | Missing/invalid admin API key            |
| 403 Forbidden             | Admin API disabled                       |
| 404 Not Found             | Resource not found                       |
| 410 Gone                  | Resource expired or inactive             |
| 429 Too Many Requests     | Rate limit exceeded                      |
| 500 Internal Server Error | Server error                             |
| 503 Service Unavailable   | Service unhealthy                        |

## Validation Rules

### URL Validation
- Must be a valid HTTP or HTTPS URL
- Maximum length: 2048 characters
- Must be an absolute URL
- Certain domains are blacklisted (localhost, 127.0.0.1, 0.0.0.0)

### Custom Alias Validation
- Minimum length: 3 characters
- Maximum length: 50 characters
- Allowed characters: letters, numbers, hyphens (-), underscores (_)
- Reserved words not allowed: api, health, admin, swagger, docs
- Must be unique

### Expiration Validation
- Minimum: 1 day
- Maximum: 3650 days (10 years)
- Must be in the future

### Pagination Validation
- Page: minimum 1
- Page size: minimum 1, maximum 100
- Sort by: CreatedAt, ClickCount, ShortCode, LastAccessedAt
- Search term: maximum 100 characters

## Error Handling

### Validation Errors (400)
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "originalUrl": ["URL must be a valid HTTP or HTTPS URL"],
    "expiresInDays": ["Expiration days must be greater than 0"]
  }
}
```

### Not Found (404)
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
  "title": "URL Not Found",
  "status": 404,
  "detail": "URL with short code 'abc123' not found"
}
```

### Internal Server Error (500)
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.6.1",
  "title": "An error occurred",
  "status": 500,
  "detail": "An internal server error occurred"
}
```

## SDK Examples

### JavaScript/TypeScript

```typescript
// Create short URL
const response = await fetch('https://localhost:8080/api/shorten', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify({
    originalUrl: 'https://example.com/long-url',
    customAlias: 'mylink',
    expiresInDays: 30
  })
});

const result = await response.json();
console.log(result.data.shortUrl);

// Get statistics
const statsResponse = await fetch('https://localhost:8080/api/urls/mylink/stats');
const stats = await statsResponse.json();
console.log(`Clicks: ${stats.data.clickCount}`);
```

### Python

```python
import requests

# Create short URL
response = requests.post(
    'https://localhost:8080/api/shorten',
    json={
        'originalUrl': 'https://example.com/long-url',
        'customAlias': 'mylink',
        'expiresInDays': 30
    }
)

result = response.json()
print(result['data']['shortUrl'])

# Get statistics
stats_response = requests.get('https://localhost:8080/api/urls/mylink/stats')
stats = stats_response.json()
print(f"Clicks: {stats['data']['clickCount']}")
```

### C#

```csharp
using System.Net.Http.Json;

var client = new HttpClient { BaseAddress = new Uri("https://localhost:8080") };

// Create short URL
var request = new CreateShortUrlRequest
{
    OriginalUrl = "https://example.com/long-url",
    CustomAlias = "mylink",
    ExpiresInDays = 30
};

var response = await client.PostAsJsonAsync("/api/shorten", request);
var result = await response.Content.ReadFromJsonAsync<ApiResponse<ShortUrlResponse>>();
Console.WriteLine(result.Data.ShortUrl);

// Get statistics
var statsResponse = await client.GetAsync("/api/urls/mylink/stats");
var stats = await statsResponse.Content.ReadFromJsonAsync<ApiResponse<UrlStatisticsResponse>>();
Console.WriteLine($"Clicks: {stats.Data.ClickCount}");
```

## Postman Collection

A Postman collection is available for easy API testing. Import the collection and configure the base URL variable.

**Environment Variables**:
- `baseUrl`: `https://localhost:8080` or `http://localhost:8080`

## Rate Limiting Details

Rate limiting is applied using a fixed window counter algorithm:

- **Window**: 1 minute
- **Limit**: 10 requests per IP address
- **Algorithm**: Fixed window counter
- **Reset**: Counter resets at the start of each minute

When rate limit is exceeded:
- HTTP 429 status code
- `retryAfter` indicates seconds until next window

## Caching Behavior

The redirect endpoint uses caching to improve performance:

- **Cache Key**: `url:{shortCode}`
- **Cache Duration**: 60 minutes (absolute), 10 minutes (sliding)
- **Cache Size**: Maximum 1000 entries
- **Eviction**: LRU (Least Recently Used)

Cache is automatically invalidated when:
- URL is deleted
- Cache expiration time is reached

## Best Practices

1. **Always validate responses**: Check the `success` field before accessing `data`
2. **Handle rate limits**: Implement exponential backoff when receiving 429
3. **Use custom aliases wisely**: They're permanent and cannot be reused
4. **Set appropriate expiration**: Balance between permanence and cleanup
5. **Monitor statistics**: Use the stats endpoint to track URL performance
6. **Handle redirects properly**: Follow 302 redirects automatically in clients
7. **Implement retry logic**: For transient failures (500, 503)

## Troubleshooting

### Common Issues

**Issue**: 400 Bad Request on URL creation
- **Cause**: Invalid URL format or blacklisted domain
- **Solution**: Verify URL is valid HTTP/HTTPS and not localhost

**Issue**: 410 Gone on redirect
- **Cause**: URL has expired or been deleted
- **Solution**: Create a new short URL

**Issue**: 429 Too Many Requests
- **Cause**: Exceeded rate limit
- **Solution**: Wait for `retryAfter` seconds before retrying

**Issue**: 404 Not Found
- **Cause**: Short code doesn't exist or typo
- **Solution**: Verify short code is correct