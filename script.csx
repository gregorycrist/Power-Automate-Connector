// Custom Connector Script for Elasticsearch Search
// This script handles request transformation and response processing

public class Script : ScriptBase
{
    public override async Task<HttpResponseMessage> ExecuteAsync()
    {
        // Get the request context
        var context = this.Context;
        var contentAsString = await this.Context.Request.Content.ReadAsStringAsync().ConfigureAwait(false);
        
        // Handle different operation types
        var operationId = this.Context.OperationId;
        
        switch (operationId)
        {
            case "KeywordSearch":
                return await HandleKeywordSearch(contentAsString);
                
            case "VectorSearch":
                return await HandleVectorSearch(contentAsString);
                
            case "HybridSearch":
                return await HandleHybridSearch(contentAsString);
                
            case "SearchIndex":
                return await HandleGenericSearch(contentAsString);
                
            default:
                return await this.Context.SendAsync(this.Context.Request, this.CancellationToken).ConfigureAwait(false);
        }
    }
    
    private async Task<HttpResponseMessage> HandleKeywordSearch(string contentAsString)
    {
        // Parse the incoming request
        var requestBody = JObject.Parse(contentAsString);
        
        // Build Elasticsearch query
        var esQuery = new JObject();
        
        // Build the bool query
        var boolQuery = new JObject();
        
        // Add multi_match for keyword search
        var multiMatch = new JObject
        {
            ["multi_match"] = new JObject
            {
                ["query"] = requestBody["query_string"],
                ["fields"] = requestBody["fields"],
                ["type"] = "best_fields",
                ["operator"] = "or"
            }
        };
        
        boolQuery["must"] = new JArray { multiMatch };
        
        // Add filters if provided
        if (requestBody["filters"] != null)
        {
            boolQuery["filter"] = requestBody["filters"];
        }
        
        esQuery["query"] = new JObject { ["bool"] = boolQuery };
        
        // Add size and from
        esQuery["size"] = requestBody["size"] ?? 10;
        esQuery["from"] = requestBody["from"] ?? 0;
        
        // Add sort if provided
        if (requestBody["sort"] != null)
        {
            esQuery["sort"] = requestBody["sort"];
        }
        
        // Add highlighting if requested
        if (requestBody["highlight"]?.Value<bool>() == true)
        {
            var highlightFields = new JObject();
            var fields = requestBody["highlight_fields"] as JArray ?? requestBody["fields"] as JArray;
            
            if (fields != null)
            {
                foreach (var field in fields)
                {
                    highlightFields[field.ToString()] = new JObject();
                }
            }
            
            esQuery["highlight"] = new JObject
            {
                ["fields"] = highlightFields,
                ["pre_tags"] = new JArray { "<mark>" },
                ["post_tags"] = new JArray { "</mark>" }
            };
        }
        
        // Update request content
        this.Context.Request.Content = CreateJsonContent(esQuery.ToString());
        
        // Execute the request
        var response = await this.Context.SendAsync(this.Context.Request, this.CancellationToken).ConfigureAwait(false);
        
        return response;
    }
    
    private async Task<HttpResponseMessage> HandleVectorSearch(string contentAsString)
    {
        // Parse the incoming request
        var requestBody = JObject.Parse(contentAsString);
        
        // Build Elasticsearch kNN query
        var esQuery = new JObject();
        
        var knnQuery = new JObject
        {
            ["field"] = requestBody["field"],
            ["query_vector"] = requestBody["query_vector"],
            ["k"] = requestBody["k"] ?? 10,
            ["num_candidates"] = requestBody["num_candidates"] ?? 100
        };
        
        // Add filter if provided
        if (requestBody["filters"] != null)
        {
            knnQuery["filter"] = requestBody["filters"];
        }
        
        // Add similarity threshold if provided
        if (requestBody["similarity"] != null)
        {
            knnQuery["similarity"] = requestBody["similarity"];
        }
        
        esQuery["knn"] = knnQuery;
        
        // Update request content
        this.Context.Request.Content = CreateJsonContent(esQuery.ToString());
        
        // Execute the request
        var response = await this.Context.SendAsync(this.Context.Request, this.CancellationToken).ConfigureAwait(false);
        
        return response;
    }
    
    private async Task<HttpResponseMessage> HandleHybridSearch(string contentAsString)
    {
        // Parse the incoming request
        var requestBody = JObject.Parse(contentAsString);
        
        // Build Elasticsearch hybrid query using sub_searches and RRF
        var esQuery = new JObject();
        
        var subSearches = new JArray();
        
        // Keyword search component
        var keywordSearch = new JObject
        {
            ["query"] = new JObject
            {
                ["multi_match"] = new JObject
                {
                    ["query"] = requestBody["keyword_query"],
                    ["fields"] = requestBody["keyword_fields"],
                    ["type"] = "best_fields"
                }
            }
        };
        
        subSearches.Add(keywordSearch);
        
        // Vector search component
        var vectorSearch = new JObject
        {
            ["query"] = new JObject
            {
                ["knn"] = new JObject
                {
                    ["field"] = requestBody["vector_field"],
                    ["query_vector"] = requestBody["query_vector"],
                    ["k"] = requestBody["k"] ?? 10,
                    ["num_candidates"] = 100
                }
            }
        };
        
        subSearches.Add(vectorSearch);
        
        // Add filters if provided (applied to both searches)
        if (requestBody["filters"] != null)
        {
            keywordSearch["query"]["bool"] = new JObject
            {
                ["must"] = keywordSearch["query"]["multi_match"],
                ["filter"] = requestBody["filters"]
            };
            keywordSearch["query"].Remove("multi_match");
            
            vectorSearch["query"]["knn"]["filter"] = requestBody["filters"];
        }
        
        // Use RRF (Reciprocal Rank Fusion) for combining results
        esQuery["sub_searches"] = subSearches;
        esQuery["rank"] = new JObject
        {
            ["rrf"] = new JObject
            {
                ["window_size"] = requestBody["k"] ?? 10,
                ["rank_constant"] = 60
            }
        };
        
        esQuery["size"] = requestBody["k"] ?? 10;
        
        // Add sort if provided
        if (requestBody["sort"] != null)
        {
            esQuery["sort"] = requestBody["sort"];
        }
        
        // Update request content
        this.Context.Request.Content = CreateJsonContent(esQuery.ToString());
        
        // Execute the request
        var response = await this.Context.SendAsync(this.Context.Request, this.CancellationToken).ConfigureAwait(false);
        
        return response;
    }
    
    private async Task<HttpResponseMessage> HandleGenericSearch(string contentAsString)
    {
        // For generic search, pass through the query as-is
        // This allows advanced users to use full Elasticsearch DSL
        return await this.Context.SendAsync(this.Context.Request, this.CancellationToken).ConfigureAwait(false);
    }
}
