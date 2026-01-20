# Testing Guide for Elasticsearch Search Connector

This guide provides comprehensive testing scenarios and examples to validate your Elasticsearch Search Connector deployment.

## Pre-Testing Setup

### 1. Prepare Test Index (baseline, no vectors)

Use this if you just need keyword/filter/sort/pagination/highlight scenarios:

```json
PUT /test-products
{
  "mappings": {
    "properties": {
      "name": { "type": "text" },
      "description": { "type": "text" },
      "category": { "type": "keyword" },
      "price": { "type": "float" },
      "in_stock": { "type": "boolean" },
      "rating": { "type": "float" },
      "created_date": { "type": "date" }
    }
  }
}
```

### 2. Index Sample Documents (baseline)

```json
POST /test-products/_bulk
{"index":{"_id":"1"}}
{"name":"Wireless Headphones","description":"High-quality Bluetooth headphones with noise cancellation","category":"electronics","price":99.99,"in_stock":true,"rating":4.5,"created_date":"2025-01-15"}
{"index":{"_id":"2"}}
{"name":"Running Shoes","description":"Comfortable athletic shoes for running and training","category":"sports","price":79.99,"in_stock":true,"rating":4.2,"created_date":"2025-01-10"}
{"index":{"_id":"3"}}
{"name":"Coffee Maker","description":"Automatic drip coffee maker with programmable timer","category":"appliances","price":49.99,"in_stock":false,"rating":4.0,"created_date":"2025-01-05"}
{"index":{"_id":"4"}}
{"name":"Laptop Backpack","description":"Durable backpack with padded laptop compartment"\,
"category":"accessories","price":39.99,"in_stock":true,"rating":4.7,"created_date":"2025-01-12"}
{"index":{"_id":"5"}}
{"name":"Wireless Mouse","description":"Ergonomic wireless mouse with precision tracking","category":"electronics","price":29.99,"in_stock":true,"rating":4.3,"created_date":"2025-01-08"}
```

> Tip: Ensure `Content-Type: application/x-ndjson` and no trailing blank line in the bulk request.

### Optional: Enable vector tests

If you want to run VectorSearch/HybridSearch, recreate the index with a small vector field and provide real numbers (no placeholders):

```json
DELETE /test-products

PUT /test-products
{
  "mappings": {
    "properties": {
      "name": { "type": "text" },
      "description": { "type": "text" },
      "category": { "type": "keyword" },
      "price": { "type": "float" },
      "in_stock": { "type": "boolean" },
      "rating": { "type": "float" },
      "created_date": { "type": "date" },
      "description_embedding": {
        "type": "dense_vector",
        "dims": 8,
        "similarity": "cosine"
      }
    }
  }
}

POST /test-products/_bulk
{"index":{"_id":"1"}}
{"name":"Wireless Headphones","description":"High-quality Bluetooth headphones with noise cancellation","category":"electronics","price":99.99,"in_stock":true,"rating":4.5,"created_date":"2025-01-15","description_embedding":[0.11,0.08,0.03,0.22,0.19,0.05,0.14,0.07]}
{"index":{"_id":"2"}}
{"name":"Running Shoes","description":"Comfortable athletic shoes for running and training","category":"sports","price":79.99,"in_stock":true,"rating":4.2,"created_date":"2025-01-10","description_embedding":[0.05,0.21,0.18,0.12,0.09,0.16,0.04,0.11]}
{"index":{"_id":"3"}}
{"name":"Coffee Maker","description":"Automatic drip coffee maker with programmable timer","category":"appliances","price":49.99,"in_stock":false,"rating":4.0,"created_date":"2025-01-05","description_embedding":[0.02,0.04,0.25,0.07,0.1,0.03,0.18,0.2]}
{"index":{"_id":"4"}}
{"name":"Laptop Backpack","description":"Durable backpack with padded laptop compartment","category":"accessories","price":39.99,"in_stock":true,"rating":4.7,"created_date":"2025-01-12","description_embedding":[0.09,0.14,0.06,0.17,0.21,0.08,0.1,0.05]}
{"index":{"_id":"5"}}
{"name":"Wireless Mouse","description":"Ergonomic wireless mouse with precision tracking","category":"electronics","price":29.99,"in_stock":true,"rating":4.3,"created_date":"2025-01-08","description_embedding":[0.12,0.1,0.07,0.2,0.16,0.09,0.11,0.13]}
```

> Vectors must be full-length (dims = 8 here). Adjust `dims` if you change vector length.

## Test Scenarios

### Test 1: Basic Keyword Search

**Objective**: Verify basic text search functionality

**Request Body (SearchIndex)**:
```json
{
  "query": {
    "multi_match": {
      "query": "wireless",
      "fields": ["name", "description"]
    }
  },
  "size": 10,
  "_source": ["name", "description", "category", "price", "in_stock", "rating", "created_date"]
}
```

**Expected Results**:
- Returns 2 documents (IDs: 1, 5)
- Both contain "wireless" in name or description
- Results sorted by relevance score

**Kibana Validation**:
```json
GET /test-products/_search
{
  "query": {
    "multi_match": {
      "query": "wireless",
      "fields": ["name", "description"]
    }
  }
}
```

**Success Criteria**:
- ✅ Status code: 200
- ✅ Returned documents match Kibana results
- ✅ Response time < 500ms

---

### Test 2: Keyword Search with Filters

**Objective**: Test filtering capabilities

**Request Body (SearchIndex)**:
```json
{
  "query": {
    "bool": {
      "must": [ { "match_all": {} } ],
      "filter": [
        { "term": { "category": "electronics" } },
        { "range": { "price": { "lte": 50 } } }
      ]
    }
  },
  "size": 10,
  "_source": ["name", "category", "price", "in_stock"]
}
```

**Expected Results**:
- Returns 1 document (ID: 5 - Wireless Mouse)
- Category is "electronics"
- Price <= $50

**Success Criteria**:
- ✅ Only electronics under $50 returned
- ✅ Filters applied correctly
- ✅ No irrelevant results

---

### Test 3: Search with Sorting

**Objective**: Verify custom sort orders

**Request Body (SearchIndex)**:
```json
{
  "query": { "match_all": {} },
  "sort": [
    { "price": "asc" },
    { "_score": "desc" }
  ],
  "size": 10,
  "_source": ["name", "price", "_score"]
}
```

**Expected Results**:
- Documents sorted by price (lowest first)
- Then by relevance score

**Success Criteria**:
- ✅ First result has lowest price ($29.99)
- ✅ Sort order matches specification
- ✅ All documents included

---

### Test 4: Pagination

**Objective**: Test result pagination

**Test Steps**:

Request 1 (First Page):
```json
{
  "query": { "match_all": {} },
  "from": 0,
  "size": 2
}
```

Request 2 (Second Page):
```json
{
  "query": { "match_all": {} },
  "from": 2,
  "size": 2
}
```

**Expected Results**:
- Request 1: Documents 1-2
- Request 2: Documents 3-4
- No duplicate results

**Success Criteria**:
- ✅ Each page returns correct number of results
- ✅ No overlap between pages
- ✅ Total hits count consistent

---

### Test 5: Vector Search

**Objective**: Validate semantic/embedding search

**Prerequisites**: Generate query embedding (use same model as indexed embeddings)

**Request Body (SearchIndex)**:
```json
{
  "knn": {
    "field": "description_embedding",
    "query_vector": [0.15, 0.25, 0.35, 0.12, 0.05, 0.02, 0.18, 0.1],
    "k": 3,
    "num_candidates": 10
  },
  "_source": ["name", "description", "category", "price", "in_stock", "rating"]
}
```

**Expected Results**:
- Returns 3 most similar documents
- Results have similarity scores
- Semantically relevant to query vector

**Kibana Validation**:
```json
GET /test-products/_search
{
  "knn": {
    "field": "description_embedding",
    "query_vector": [0.15, 0.25, ...],
    "k": 3,
    "num_candidates": 10
  }
}
```

**Success Criteria**:
- ✅ Returns K results
- ✅ Results ordered by similarity
- ✅ Vector dimensions match index config

---

### Test 6: Vector Search with Filters

**Objective**: Test pre-filtering in vector search

**Request Body (SearchIndex)**:
```json
{
  "knn": {
    "field": "description_embedding",
    "query_vector": [0.15, 0.25, 0.35, 0.12, 0.05, 0.02, 0.18, 0.1],
    "k": 5,
    "num_candidates": 10,
    "filter": { "term": { "in_stock": true } }
  }
}
```

**Expected Results**:
- Only in-stock products returned
- Results are semantically similar
- Filter applied before KNN

**Success Criteria**:
- ✅ All results have `in_stock: true`
- ✅ Vector search still accurate
- ✅ Performance acceptable

---

### Test 7: Hybrid Search

**Objective**: Combine keyword and vector search

**Request Body (SearchIndex)**:
```json
{
  "sub_searches": [
    {
      "query": {
        "multi_match": {
          "query": "bluetooth headphones",
          "fields": ["name", "description"]
        }
      }
    },
    {
      "knn": {
        "field": "description_embedding",
        "query_vector": [0.1, 0.2, 0.3, 0.05, 0.07, 0.12, 0.08, 0.09],
        "k": 5,
        "num_candidates": 10
      }
    }
  ],
  "rank": {
    "rrf": {
      "window_size": 5,
      "rank_constant": 60
    }
  }
}
```

**Expected Results**:
- Combines text and semantic search
- Uses RRF to merge results
- Balance of exact matches and semantic similarity

**Kibana Validation**:
```json
GET /test-products/_search
{
  "sub_searches": [
    {
      "query": {
        "multi_match": {
          "query": "bluetooth headphones",
          "fields": ["name", "description"]
        }
      }
    },
    {
      "query": {
        "knn": {
          "field": "description_embedding",
          "query_vector": [0.1, 0.2, ...],
          "k": 5,
          "num_candidates": 10
        }
      }
    }
  ],
  "rank": {
    "rrf": {
      "window_size": 5,
      "rank_constant": 60
    }
  }
}
```

**Success Criteria**:
- ✅ Results combine both search types
- ✅ Keyword matches ranked appropriately
- ✅ Semantic matches included

---

### Test 8: Complex Filters

**Objective**: Test advanced filter combinations

**Power Automate Configuration**:
- **Operation**: KeywordSearch
- **Index**: `test-products`
- **Query String**: `*`
- **Fields**: `["name"]`
- **Filters**:
  ```json
  {
    "bool": {
      "must": [
        {
          "range": {
            "rating": { "gte": 4.0 }
          }
        }
      ],
      "filter": [
        {
          "term": { "in_stock": true }
        }
      ],
      "should": [
        {
          "term": { "category": "electronics" }
        },
        {
          "term": { "category": "sports" }
        }
      ],
      "minimum_should_match": 1,
      "must_not": [
        {
          "range": {
            "price": { "gt": 100 }
          }
        }
      ]
    }
  }
  ```

**Expected Results**:
- In stock: true
- Rating >= 4.0
- Category is electronics OR sports
- Price <= $100

**Success Criteria**:
- ✅ All boolean conditions met
- ✅ should clause works correctly
- ✅ must_not excludes expensive items

---

### Test 9: Highlighting

**Objective**: Test result highlighting

**Request Body (SearchIndex)**:
```json
{
  "query": {
    "multi_match": {
      "query": "wireless bluetooth",
      "fields": ["name", "description"]
    }
  },
  "highlight": {
    "fields": {
      "name": {},
      "description": {}
    }
  }
}
```

**Expected Results**:
- Matching terms wrapped in `<mark>` tags
- Highlights in response `highlight` field

**Example Response**:
```json
{
  "hits": {
    "hits": [
      {
        "_source": {
          "name": "Wireless Headphones"
        },
        "highlight": {
          "name": ["<mark>Wireless</mark> Headphones"],
          "description": ["High-quality <mark>Bluetooth</mark> headphones"]
        }
      }
    ]
  }
}
```

**Success Criteria**:
- ✅ Highlights present in response
- ✅ Correct terms highlighted
- ✅ Markup formatting correct

---

### Test 10: Error Handling - Invalid Index

**Objective**: Test error responses

**Request Body (SearchIndex)**:
```json
{
  "query": { "match": { "field": "test" } },
  "size": 1
}
```

**Expected Results**:
- Status code: 404
- Error message: "Index not found"

**Success Criteria**:
- ✅ Proper error code returned
- ✅ Descriptive error message
- ✅ Flow handles error gracefully

---

### Test 11: Error Handling - Invalid Query

**Objective**: Test malformed query handling

**Power Automate Configuration**:
- **Operation**: SearchIndex
- **Index**: `test-products`
- **Query**: `{ "invalid": "query_structure" }`

**Expected Results**:
- Status code: 400
- Error message describes parsing error

**Success Criteria**:
- ✅ Returns 400 Bad Request
- ✅ Error message helpful
- ✅ No system crash

---

### Test 12: Performance - Large Result Set

**Objective**: Test with large result size

**Request Body (SearchIndex)**:
```json
{
  "query": { "match_all": {} },
  "size": 1000,
  "_source": ["name"]
}
```

**Expected Results**:
- Returns up to 1000 results
- Response time reasonable (< 5s)

**Success Criteria**:
- ✅ Response time acceptable
- ✅ All results returned
- ✅ No timeout errors

---

### Test 13: Date Range Filters

**Objective**: Test date-based filtering

**Request Body (SearchIndex)**:
```json
{
  "query": {
    "bool": {
      "must": [ { "match_all": {} } ],
      "filter": [
        {
          "range": {
            "created_date": { "gte": "2025-01-10", "lte": "2025-01-15" }
          }
        }
      ]
    }
  }
}
```

**Expected Results**:
- Only documents created between Jan 10-15
- Date filtering accurate

**Success Criteria**:
- ✅ Correct date range applied
- ✅ No documents outside range
- ✅ Date format handled correctly

## Integration Testing

### Test 14: Flow Integration

**Objective**: Test in complete Power Automate flow

**Flow Design**:
1. **Trigger**: Manual with text input
2. **Action**: SearchIndex with input from trigger (populate `query` accordingly)
3. **Condition**: Check if results > 0
4. **Yes Branch**: Send email with results
5. **No Branch**: Log no results found

**Test Cases**:
- Input with results: "wireless"
- Input with no results: "xyz123abc"

**Success Criteria**:
- ✅ Flow runs successfully
- ✅ Correct branch taken
- ✅ Data passed correctly between actions

---

### Test 15: Multi-Connector Flow

**Objective**: Combine with other connectors

**Flow Design**:
1. **Trigger**: SharePoint - When file created
2. **Action**: Azure OpenAI - Generate embeddings from file text
3. **Action**: Elasticsearch Connector - Vector Search using embeddings
4. **Action**: Outlook - Send email with top results

**Success Criteria**:
- ✅ Data flows between connectors
- ✅ Embeddings format compatible
- ✅ Results properly formatted in email

## Performance Testing

### Metrics to Track

- **Response Time**: Target < 500ms for simple queries
- **Timeout Rate**: Target < 1%
- **Error Rate**: Target < 0.1%
- **Throughput**: Test concurrent requests

### Load Testing Approach

1. Create 10 test flows
2. Trigger simultaneously
3. Monitor:
   - Average response time
   - Error rates
   - Elasticsearch cluster metrics

## Security Testing

### Test 16: API Key Validation

**Test Cases**:
1. Invalid API key format
2. Expired API key
3. API key without read permissions
4. No API key provided

**Expected Results**: All should return 401 Unauthorized

---

### Test 17: Index Access Control

**Setup**: Create API key with access to specific indices only

**Test Cases**:
1. Search allowed index: Should succeed
2. Search restricted index: Should fail with 403

## Regression Testing Checklist

Run after any connector updates:

- [ ] All basic search types work
- [ ] Filters apply correctly
- [ ] Sorting functions properly
- [ ] Pagination works
- [ ] Error handling unchanged
- [ ] Performance not degraded
- [ ] Security still enforced

## Test Results Template

Document test results using this format:

```
Test ID: [Number]
Test Name: [Name]
Date: [Date]
Tester: [Name]
Status: [Pass/Fail]
Response Time: [ms]
Notes: [Any observations]
```

## Automated Testing

### Create Test Flow Collection

Build a master flow that:
1. Runs all test scenarios
2. Collects results
3. Generates test report
4. Emails summary

### Continuous Validation

Schedule weekly test flow execution to catch:
- API changes
- Performance degradation
- Security issues

## Troubleshooting Failed Tests

### Common Issues

**Issue**: Tests work in Kibana but not connector

**Solution**:
- Check request format transformation
- Verify host/path configuration
- Review authentication headers

---

**Issue**: Intermittent failures

**Solution**:
- Check Elasticsearch cluster health
- Monitor network connectivity
- Review rate limiting

---

**Issue**: Performance degradation

**Solution**:
- Analyze slow queries in Elasticsearch
- Optimize index mappings
- Reduce result set sizes

## Next Steps After Testing

1. ✅ Document test results
2. ✅ Create user acceptance test scenarios
3. ✅ Build example flows for users
4. ✅ Set up monitoring alerts
5. ✅ Plan production rollout
