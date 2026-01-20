# Elasticsearch Search Connector for Microsoft Power Automate

A custom connector that enables Power Automate to perform keyword (BM25), vector, and hybrid search operations on Elasticsearch 9.x Cloud deployments.

## Features

- **Keyword Search (BM25)**: Traditional full-text search with relevance scoring
- **Vector Search (KNN)**: Semantic search using embeddings and k-nearest neighbors
- **Hybrid Search**: Combines keyword and vector search with Reciprocal Rank Fusion (RRF)
- **Advanced Filtering**: Apply filters to refine search results
- **Sorting**: Custom sort orders for results
- **Pagination**: Support for large result sets with from/size parameters
- **Highlighting**: Automatic text highlighting for keyword matches

## Prerequisites

1. **Elasticsearch Cloud Account**: Active Elastic Cloud deployment (version 9.x)
2. **API Key**: Generated from Kibana (Stack Management > Security > API Keys)
3. **Power Platform Environment**: Access to Power Automate with custom connector permissions
4. **Index with Data**: At least one Elasticsearch index with documents

## Installation

### Method 1: Power Automate Portal (Recommended)

1. **Navigate to Custom Connectors**
   - Go to [Power Automate](https://make.powerautomate.com)
   - Select your environment
   - Navigate to **Data** > **Custom connectors**

2. **Create New Custom Connector**
   - Click **+ New custom connector** > **Import an OpenAPI file**
   - Upload `apiDefinition.swagger.json`
   - Name: "Elasticsearch Search Connector"
   - Click **Continue**

3. **Configure General Settings**
   - **Host**: Enter your Elasticsearch endpoint hostname (e.g., `your-deployment.es.cloud`)
   - **Base URL**: `/`
   - **Scheme**: `HTTPS`

4. **Configure Security**
   - Authentication type: **API Key**
   - Parameter label: `Authorization`
   - Parameter name: `Authorization`
   - Parameter location: `Header`
   - Click **Next**

5. **Review Definition**
   - Review the operations (SearchIndex, KeywordSearch, VectorSearch, HybridSearch)
   - Click **Next**

6. **Test the Connector**
   - Click **Create connector**
   - Create a new connection
   - Enter your Elasticsearch endpoint
   - Enter your API Key in format: `ApiKey <your-base64-encoded-key>`
   - Test a simple search operation

### Method 2: PowerShell Deployment

```powershell
# Install Power Platform CLI
Install-Module -Name Microsoft.PowerApps.Administration.PowerShell

# Connect to your environment
Add-PowerAppsAccount

# Deploy the connector
paconn create --api-def apiDefinition.swagger.json --api-prop apiProperties.json
```

## Configuration

### Getting Your Elasticsearch Endpoint

1. Log in to [Elastic Cloud Console](https://cloud.elastic.co/)
2. Select your deployment
3. Copy the **Elasticsearch endpoint** (e.g., `https://your-deployment.es.cloud:443`)

### Creating an API Key

1. Log in to Kibana
2. Navigate to **Stack Management** > **Security** > **API Keys**
3. Click **Create API Key**
4. Configure permissions:
   ```json
   {
     "my-api-key": {
       "cluster": ["monitor"],
       "indices": [
         {
           "names": ["*"],
           "privileges": ["read"]
         }
       ]
     }
   }
   ```
5. Copy the generated API key
6. Format for connector: `ApiKey <your-key>`

## Usage Examples

### Example 1: Keyword Search

Search for documents containing "machine learning" in title or description fields:

```json
{
  "index": "articles",
  "body": {
    "query_string": "machine learning",
    "fields": ["title", "description"],
    "size": 20,
    "filters": {
      "term": {
        "status": "published"
      }
    },
    "sort": [
      {
        "_score": "desc"
      },
      {
        "publish_date": "desc"
      }
    ]
  }
}
```

### Example 2: Vector Search

Semantic search using embeddings:

```json
{
  "index": "documents",
  "body": {
    "field": "content_embedding",
    "query_vector": [0.123, -0.456, 0.789, ...], // 384-dim vector
    "k": 10,
    "num_candidates": 100,
    "filters": {
      "range": {
        "created_date": {
          "gte": "2025-01-01"
        }
      }
    }
  }
}
```

### Example 3: Hybrid Search

Combine keyword and vector search:

```json
{
  "index": "products",
  "body": {
    "keyword_query": "wireless headphones",
    "keyword_fields": ["name", "description"],
    "vector_field": "description_embedding",
    "query_vector": [0.234, -0.567, ...],
    "keyword_weight": 0.4,
    "vector_weight": 0.6,
    "k": 15,
    "filters": {
      "bool": {
        "must": [
          {
            "range": {
              "price": {
                "lte": 200
              }
            }
          },
          {
            "term": {
              "in_stock": true
            }
          }
        ]
      }
    }
  }
}
```

### Example 4: Advanced Filtering

Search with multiple filters:

```json
{
  "index": "customers",
  "body": {
    "query_string": "premium",
    "fields": ["tier", "notes"],
    "filters": {
      "bool": {
        "must": [
          {
            "range": {
              "total_purchases": {
                "gte": 1000
              }
            }
          }
        ],
        "filter": [
          {
            "term": {
              "active": true
            }
          }
        ],
        "must_not": [
          {
            "term": {
              "blocked": true
            }
          }
        ]
      }
    }
  }
}
```

## Power Automate Flow Examples

### Example Flow: Search and Send Email

1. **Add Trigger**: Manual trigger or scheduled
2. **Add Action**: "Elasticsearch Search Connector" > "Keyword Search"
   - Index: `support_tickets`
   - Query String: `urgent priority`
   - Fields: `["subject", "description"]`
   - Size: `10`
3. **Add Action**: Apply to each (loop through results)
4. **Add Action**: Send email with search results

### Example Flow: Hybrid Search with Azure OpenAI

1. **Add Trigger**: HTTP request received
2. **Add Action**: Azure OpenAI > Create Embeddings
   - Input: User query text
3. **Add Action**: Elasticsearch Search Connector > Hybrid Search
   - Keyword Query: `@{triggerBody()['query']}`
   - Query Vector: `@{body('Create_Embeddings')['data'][0]['embedding']}`
4. **Add Action**: Respond to HTTP request with results

## Troubleshooting

### Common Issues

**401 Unauthorized**
- Verify API key format: `ApiKey <key>`
- Check API key permissions in Kibana
- Ensure API key hasn't expired

**404 Index Not Found**
- Verify index name is correct (case-sensitive)
- Check index exists in Kibana Dev Tools: `GET /_cat/indices`

**400 Bad Request**
- Validate query syntax using Kibana Dev Tools
- Check field names match your index mapping
- Ensure vector dimensions match index configuration

**Connection Timeout**
- Verify Elasticsearch endpoint URL
- Check firewall/network rules
- Ensure port 443 is accessible

### Testing Queries

Test queries directly in Kibana Dev Tools before using in Power Automate:

```
GET /your-index/_search
{
  "query": {
    "match": {
      "field": "value"
    }
  }
}
```

## API Operations Reference

### 1. SearchIndex
**Description**: Generic search with full Elasticsearch DSL support  
**Path**: `/{index}/_search`  
**Method**: POST  
**Use Case**: Advanced users who want full control over query DSL

### 2. KeywordSearch
**Description**: BM25 full-text search  
**Path**: `/{index}/_search/keyword`  
**Method**: POST  
**Use Case**: Traditional text search with filters and sorting

### 3. VectorSearch
**Description**: K-nearest neighbors semantic search  
**Path**: `/{index}/_search/vector`  
**Method**: POST  
**Use Case**: Embedding-based similarity search

### 4. HybridSearch
**Description**: Combined keyword + vector search with RRF  
**Path**: `/{index}/_search/hybrid`  
**Method**: POST  
**Use Case**: Best of both worlds - text and semantic search

## Performance Tips

1. **Limit Result Size**: Use reasonable `size` values (10-100) to avoid performance issues
2. **Use Filters**: Apply filters before full-text search when possible
3. **Index Design**: Ensure proper field mappings for vector fields (dense_vector type)
4. **Pagination**: Use `from` and `size` for pagination instead of retrieving all results
5. **Source Filtering**: Use `_source` to return only needed fields

## Security Best Practices

1. **API Key Permissions**: Grant minimal required permissions (read-only for search)
2. **Key Rotation**: Rotate API keys regularly
3. **Environment Variables**: Store sensitive data in Power Automate environment variables
4. **Network Security**: Use Elastic Cloud's IP filtering if possible
5. **Audit Logging**: Enable Elasticsearch audit logs to track API usage

## Limitations

- Maximum result size: 10,000 documents (Elasticsearch limitation)
- Vector dimensions: Must match index configuration
- Timeout: 30 seconds default (configurable in Elasticsearch)
- Rate limiting: Subject to Elastic Cloud tier limits

## Support and Resources

- [Elasticsearch Documentation](https://www.elastic.co/guide/en/elasticsearch/reference/9.0/index.html)
- [Power Automate Custom Connectors](https://docs.microsoft.com/en-us/connectors/custom-connectors/)
- [Elasticsearch Query DSL](https://www.elastic.co/guide/en/elasticsearch/reference/9.0/query-dsl.html)
- [Vector Search Guide](https://www.elastic.co/guide/en/elasticsearch/reference/9.0/knn-search.html)

## License

This connector is provided as-is for use with Microsoft Power Automate and Elasticsearch.

## Version History

- **1.0.0** (2026-01-20): Initial release
  - Keyword search (BM25)
  - Vector search (KNN)
  - Hybrid search (RRF)
  - Filtering and sorting support
  - Elasticsearch 9.x compatibility
