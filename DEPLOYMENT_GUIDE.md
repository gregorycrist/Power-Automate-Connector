# Deployment Guide for Elasticsearch Search Connector

This guide provides detailed instructions for deploying the Elasticsearch Search Connector to Microsoft Power Automate.

## Table of Contents

1. [Prerequisites](#prerequisites)
2. [Deployment Methods](#deployment-methods)
3. [Step-by-Step Deployment](#step-by-step-deployment)
4. [Post-Deployment Configuration](#post-deployment-configuration)
5. [Testing](#testing)
6. [Troubleshooting](#troubleshooting)

## Prerequisites

### Required Access

- [ ] Power Platform environment with custom connector creation permissions
- [ ] Elasticsearch Cloud deployment (version 9.x)
- [ ] Elasticsearch API key with appropriate permissions
- [ ] Power Automate Premium or Per-User license (required for custom connectors)

### Required Information

Before deployment, gather:

1. **Elasticsearch Endpoint**: `https://your-deployment.es.cloud:443`
2. **API Key**: Generated from Kibana
3. **Index Names**: List of indices you'll search
4. **Field Mappings**: Understanding of your index structure

## Deployment Methods

### Option 1: Power Automate Web Portal (Easiest)

Best for: First-time users, single environment deployments

**Time Required**: 10-15 minutes

**Steps**: See [Detailed Web Portal Deployment](#web-portal-deployment)

### Option 2: Power Platform CLI (Recommended for IT)

Best for: Multiple environments, automated deployments, version control

**Time Required**: 5-10 minutes (after CLI setup)

**Steps**: See [CLI Deployment](#cli-deployment)

### Option 3: Power Platform Build Tools (Enterprise)

Best for: CI/CD pipelines, managed ALM processes

**Time Required**: 20-30 minutes (initial setup)

**Steps**: See [Build Tools Deployment](#build-tools-deployment)

## Step-by-Step Deployment

### Web Portal Deployment

#### Step 1: Access Custom Connectors

1. Navigate to [Power Automate](https://make.powerautomate.com)
2. Sign in with your organizational account
3. Select the target environment from the environment picker (top-right)
4. In the left navigation, click **Data** > **Custom connectors**

#### Step 2: Create Connector

1. Click **+ New custom connector** (top-right)
2. Select **Import an OpenAPI file**
3. In the dialog:
   - **Connector name**: `Elasticsearch Search Connector`
   - **OpenAPI file**: Browse and select `apiDefinition.swagger.json`
4. Click **Continue**

#### Step 3: Configure General Tab

1. **General Information**
   - **Icon**: Upload a custom icon (optional, 1MB max, 1:1 ratio recommended)
   - **Icon background color**: `#005571` (Elasticsearch brand color)
   - **Description**: Use the description from the swagger file or customize

2. **Host** (Critical)
   - Remove `your-deployment.es.cloud` placeholder
   - Enter your actual Elasticsearch endpoint hostname
   - Example: `my-company-prod.es.us-central1.gcp.cloud.es.io`
   - **Do NOT include** `https://` or port number

3. **Base URL**
   - Keep as: `/`

4. **Scheme**
   - Select: `HTTPS` only

5. Click **Security** to proceed

#### Step 4: Configure Security Tab

1. **Authentication type**
   - Select: `API Key`

2. **API Key Configuration**
   - **Parameter label**: `Authorization`
   - **Parameter name**: `Authorization`
   - **Parameter location**: `Header`

3. Click **Definition** to proceed

#### Step 5: Review Definition Tab

The swagger file defines these operations. Review each:

1. **SearchIndex** - Generic search with full DSL
2. **KeywordSearch** - BM25 text search
3. **VectorSearch** - KNN semantic search
4. **HybridSearch** - Combined search with RRF

**Optional Customization**:
- Edit operation summaries/descriptions
- Modify parameter labels for better UX
- Adjust default values

Click **Code (Preview)** to proceed

#### Step 6: Code Tab (Optional)

If you want to use the custom transformation script:

1. Toggle **Code** to **Enabled**
2. Paste contents from `script.csx`
3. This script transforms simplified requests into full Elasticsearch queries

**Note**: Code is optional. The connector works without it, but requires users to provide full Elasticsearch query DSL.

Click **Test** to proceed

#### Step 7: Create Connector

1. Click **Create connector** (top-right)
2. Wait for confirmation message
3. Connector is now created but not connected

### CLI Deployment

#### Step 1: Install Power Platform CLI

**Windows (Admin PowerShell)**:
```powershell
# Install using PowerShell
Install-Module -Name Microsoft.PowerApps.CLI -Force -Scope CurrentUser
```

**macOS/Linux**:
```bash
# Install using npm
npm install -g @microsoft/powerplatform-cli
```

**Verify Installation**:
```bash
pac connector --help
```

#### Step 2: Authenticate

```bash
# Interactive authentication
pac auth create --environment https://your-org.crm.dynamics.com

# Or use service principal (automated scenarios)
pac auth create \
  --tenant YOUR_TENANT_ID \
  --applicationId YOUR_APP_ID \
  --clientSecret YOUR_SECRET \
  --cloud Public
```

#### Step 3: Update Settings File

Edit `settings.json`:

```json
{
  "connectorId": "elasticsearch-search-connector",
  "environment": "YOUR_ENVIRONMENT_ID",
  "apiDefinition": "apiDefinition.swagger.json",
  "apiProperties": "apiProperties.json"
}
```

Get your environment ID:
```bash
pac org list
```

#### Step 4: Deploy Connector

```bash
# Navigate to connector directory
cd /path/to/elasticsearch-powerautomate-connector

# Create connector
pac connector create \
  --api-definition-file apiDefinition.swagger.json \
  --api-properties-file apiProperties.json \
  --icon icon.png \
  --environment YOUR_ENVIRONMENT_ID
```

#### Step 5: Verify Deployment

```bash
# List connectors in environment
pac connector list --environment YOUR_ENVIRONMENT_ID

# Get connector details
pac connector show --connector-id elasticsearch-search-connector
```

## Post-Deployment Configuration

### Create Connection

After deploying the connector, create a connection:

#### Via Web Portal

1. Navigate to **Data** > **Connections**
2. Click **+ New connection**
3. Search for "Elasticsearch"
4. Click your custom connector
5. Fill in connection details:
   - **Elasticsearch Endpoint**: Full URL with protocol and port
     - Example: `https://my-deployment.es.cloud:443`
   - **API Key**: Full key with prefix
     - Format: `ApiKey base64EncodedKey`
     - Example: `ApiKey VnVhQ2ZIWUJSdWI5dTJT...`
6. Click **Create**

#### Via CLI

```bash
pac connector connection create \
  --connector-id elasticsearch-search-connector \
  --environment YOUR_ENVIRONMENT_ID \
  --connection-parameters '{"api_key":"ApiKey YOUR_KEY","elasticsearch_endpoint":"https://your-deployment.es.cloud:443"}'
```

### Share Connector (Optional)

To allow others in your organization to use the connector:

1. Navigate to **Data** > **Custom connectors**
2. Click the **...** menu on your connector
3. Select **Share**
4. Add users/security groups
5. Assign permissions:
   - **Can view**: View and use in flows
   - **Can view and share**: Additionally share with others
   - **Can edit**: Full control including modifications

## Testing

### Test in Connector Portal

1. Navigate to **Custom connectors** > **Elasticsearch Search Connector**
2. Click **Edit**
3. Go to **Test** tab
4. Select your connection from dropdown
5. Test **KeywordSearch** operation:

```json
{
  "index": "test-index",
  "query_string": "test",
  "fields": ["title", "content"],
  "size": 5
}
```

6. Click **Test operation**
7. Verify 200 response with results

### Test in Power Automate Flow

1. Create new **Instant cloud flow**
2. Trigger: **Manually trigger a flow**
3. Add action: Search for "Elasticsearch"
4. Select **Keyword Search**
5. Configure:
   - **Index Name**: Your test index
   - **Query String**: "test search"
   - **Search Fields**: `["title"]`
   - **Result Size**: 10
6. Add **Compose** action with input: `@{body('Keyword_Search')}`
7. Save and test flow
8. Check run history for results

### Test in Kibana (Baseline)

Compare connector results with direct Kibana queries:

```
GET /your-index/_search
{
  "query": {
    "multi_match": {
      "query": "test",
      "fields": ["title", "content"]
    }
  },
  "size": 5
}
```

Results should match between Kibana and connector.

## Troubleshooting

### Connector Creation Fails

**Error**: "Invalid OpenAPI specification"

**Solution**:
- Validate JSON syntax: Use [JSONLint](https://jsonlint.com/)
- Check swagger version: Must be 2.0 for Power Automate
- Verify all required fields are present

---

**Error**: "Host name is invalid"

**Solution**:
- Remove `https://` protocol from host
- Remove port number from host
- Use just the hostname: `deployment.es.cloud`

### Connection Fails

**Error**: "401 Unauthorized"

**Solution**:
1. Verify API key format: `ApiKey <base64-key>`
2. Check space between "ApiKey" and key value
3. Generate new API key in Kibana
4. Verify API key permissions:
   ```json
   {
     "indices": [{
       "names": ["*"],
       "privileges": ["read"]
     }]
   }
   ```

---

**Error**: "Unable to connect to the remote server"

**Solution**:
1. Verify endpoint URL includes protocol: `https://`
2. Include port if non-standard: `:443`
3. Check network connectivity
4. Verify Elasticsearch Cloud deployment is running
5. Check IP allowlist in Elastic Cloud (if configured)

### Search Operation Fails

**Error**: "404 Index not found"

**Solution**:
- Verify index name (case-sensitive)
- Check index exists: Kibana > Dev Tools > `GET /_cat/indices`
- Ensure API key has access to index

---

**Error**: "400 Bad Request - Parsing error"

**Solution**:
1. Validate query structure
2. Test query in Kibana Dev Tools first
3. Check field names match index mapping
4. Verify JSON structure is correct

---

**Error**: "Vector search fails - Incorrect dimensions"

**Solution**:
1. Check vector field mapping in index:
   ```
   GET /your-index/_mapping
   ```
2. Verify `dense_vector` type and dimensions
3. Ensure query vector length matches mapping
4. Example mapping:
   ```json
   {
     "embeddings": {
       "type": "dense_vector",
       "dims": 384,
       "similarity": "cosine"
     }
   }
   ```

### Performance Issues

**Issue**: Slow response times

**Solution**:
1. Reduce `size` parameter (try 10-20 instead of 100+)
2. Use filters to narrow results
3. Limit `_source` fields returned
4. Check Elasticsearch cluster health
5. Consider index optimization

---

**Issue**: Timeout errors

**Solution**:
1. Increase timeout in connector settings (if available)
2. Simplify query complexity
3. Add more specific filters
4. Check Elasticsearch query performance:
   ```
   GET /your-index/_search?explain=true
   ```

## Advanced Configuration

### Custom Code Script

To enable request transformation, add the custom script:

1. Edit connector
2. Navigate to **Code** tab
3. Toggle **Code Enabled**
4. Paste `script.csx` content
5. Update connector

Benefits:
- Simplified API for users
- Automatic query transformation
- Error handling and validation

### Environment Variables

For production deployments, use environment variables:

```json
{
  "connectionParameters": {
    "elasticsearch_endpoint": {
      "type": "string",
      "uiDefinition": {
        "constraints": {
          "required": "true"
        }
      }
    }
  }
}
```

Reference in flows: `@parameters('ELASTICSEARCH_ENDPOINT')`

### Multiple Environments

Deploy to dev, test, and prod:

```bash
# Development
pac connector create --environment DEV_ENV_ID --settings-file settings.dev.json

# Test
pac connector create --environment TEST_ENV_ID --settings-file settings.test.json

# Production
pac connector create --environment PROD_ENV_ID --settings-file settings.prod.json
```

### Solution Package (ALM)

For managed deployments:

1. Create solution in Power Automate
2. Add custom connector to solution
3. Export solution as zip
4. Import to target environments
5. Configure connections post-import

## Monitoring and Maintenance

### Monitoring

1. **Elasticsearch Logs**
   - Kibana > Observability > Logs
   - Filter by API key ID
   - Monitor search performance

2. **Power Automate Analytics**
   - Flow run history
   - Success/failure rates
   - Performance metrics

3. **Connection Health**
   - Test connection regularly
   - Monitor API key expiration
   - Check rate limits

### Maintenance

- **API Key Rotation**: Every 90 days recommended
- **Connector Updates**: When Elasticsearch version updates
- **Performance Review**: Monthly analysis of slow queries
- **User Feedback**: Gather insights for improvements

## Support

For issues:

1. Check this deployment guide
2. Review main README.md
3. Test query in Kibana first
4. Check Power Automate flow run history
5. Review Elasticsearch logs

## Next Steps

After successful deployment:

1. Create example flows for your team
2. Document your index schemas
3. Train users on connector capabilities
4. Set up monitoring and alerts
5. Plan regular maintenance windows

## Checklist

Pre-Deployment:
- [ ] Elasticsearch Cloud deployment ready
- [ ] API key generated with correct permissions
- [ ] Power Platform environment selected
- [ ] Custom connector permissions confirmed

Deployment:
- [ ] Connector created successfully
- [ ] Connection configured and tested
- [ ] Test flow created and validated
- [ ] Results match Kibana queries

Post-Deployment:
- [ ] Connector shared with team
- [ ] Documentation provided to users
- [ ] Monitoring configured
- [ ] Maintenance plan established
