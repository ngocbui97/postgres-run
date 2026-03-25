# Multi-Database Query Executor - Complete Testing Guide

## Application Overview
This application allows users to execute SQL queries across multiple PostgreSQL databases matching a specified pattern. It features a maximized full-screen interface with connection profiles, query history, transaction management with rollback capabilities, and real-time execution statistics.

## Prerequisites
- .NET 8.0 Runtime
- PostgreSQL Server installed
- At least two databases for testing (e.g., tenant_1, tenant_2)
- Valid PostgreSQL user credentials with access to target databases

## Test Environment Setup

### 1. Database Setup
```sql
-- Create test databases
CREATE DATABASE tenant_1;
CREATE DATABASE tenant_2;
CREATE DATABASE tenant_3;

-- In each database, create a test table
CREATE TABLE test_table (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100),
    created_date TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Add some test data
INSERT INTO test_table (name) VALUES ('Test Record 1');
INSERT INTO test_table (name) VALUES ('Test Record 2');
```

## Test Scenarios

### 1. Connection Management

#### Test Case 1.1: Save Valid Connection
1. Enter connection details:
   - Host: localhost
   - Port: 5432
   - Username: [your_postgres_user]
   - Password: [your_password]
2. Click "Save"
**Expected Result**: Success message displayed, settings saved to DbConnectionSettings.json

#### Test Case 1.2: Test Connection
1. Enter valid connection details
2. Click "Test Connection"
**Expected Result**: "Connection successful!" message displayed

#### Test Case 1.3: Invalid Connection
1. Enter invalid connection details (e.g., wrong password)
2. Click "Test Connection"
**Expected Result**: Error message with connection failure details

#### Test Case 1.4: Password Visibility Toggle
1. Enter password
2. Click eye icon (👁) button
**Expected Result**: Password should toggle between visible and masked

### 2. Connection Profiles

#### Test Case 2.1: Save Profile
1. Enter connection details
2. Click "💾 Save" button next to Profile dropdown
3. Enter profile name (e.g., "LocalDev")
**Expected Result**: Profile saved and appears in dropdown, saved to ConnectionProfiles.json

#### Test Case 2.2: Load Profile
1. Select a saved profile from dropdown
**Expected Result**: All connection fields auto-filled with profile data

#### Test Case 2.3: Delete Profile
1. Select a profile from dropdown
2. Click "🗑 Del" button
3. Confirm deletion
**Expected Result**: Profile removed from dropdown and file

### 3. Database Pattern Matching

#### Test Case 3.1: Valid Pattern
1. Enter pattern: `^tenant_.*`
**Expected Result**: Should match tenant_1, tenant_2, tenant_3 (shown in status bar after execution)

#### Test Case 3.2: Specific Database
1. Enter pattern: `tenant_1`
**Expected Result**: Should match only tenant_1

#### Test Case 3.3: No Match Pattern
1. Enter pattern: `^nonexistent_.*`
**Expected Result**: "No databases match the specified pattern" message

### 4. Query Execution

#### Test Case 4.1: Simple Select Query
1. Enter query:
```sql
SELECT * FROM test_table;
```
2. Enter pattern: `^tenant_.*`
3. Click "▶ Execute"
**Expected Result**: 
- Success entries for each database in logs
- Green background for success rows
- "Total Rows Affected" updated
- Statistics panel shows success count

#### Test Case 4.2: Insert Query
1. Enter query:
```sql
INSERT INTO test_table (name) VALUES ('Test Insert');
```
2. Enter pattern: `^tenant_.*`
3. Click Execute
**Expected Result**: 
- 1 row affected message for each database
- Total Rows Affected shows cumulative count

#### Test Case 4.3: Batch Size Parameter
1. Set Batch Size to 5
2. Enter query:
```sql
DELETE FROM test_table LIMIT @batchSize;
```
3. Click Execute
**Expected Result**: Query executed with @batchSize replaced by 5

#### Test Case 4.4: Query with Validation Error
1. Leave Query field empty
2. Click Execute
**Expected Result**: "Please enter a query" validation message

#### Test Case 4.5: Pattern Validation Error
1. Enter a valid query
2. Leave DB Pattern empty
3. Click Execute
**Expected Result**: "Please enter a database pattern" validation message

### 5. Rollback Testing

#### Test Case 5.1: Failed Query with Rollback
1. Check "Rollback on error"
2. Enter invalid query:
```sql
INSERT INTO nonexistent_table (name) VALUES ('Test');
```
3. Click Execute
**Expected Result**: 
- Error entries with red background
- "Rolled back" messages in logs
- Error count incremented in statistics

#### Test Case 5.2: Failed Query without Rollback
1. Uncheck "Rollback on error"
2. Enter query that will fail
3. Click Execute
**Expected Result**: Error messages without rollback confirmation

### 6. Query History

#### Test Case 6.1: Automatic History Saving
1. Execute several different queries
2. Check History dropdown
**Expected Result**: Recent queries appear in dropdown (max 20, most recent first)

#### Test Case 6.2: Load from History
1. Select a query from History dropdown
2. Click "📥 Load"
**Expected Result**: Selected query loaded into Query textbox

#### Test Case 6.3: History Persistence
1. Execute a query
2. Close and restart application
3. Check History dropdown
**Expected Result**: Previous queries still available (saved in QueryHistory.json)

### 7. File Operations

#### Test Case 7.1: Browse and Load SQL File
1. Click "Browse..."
2. Select a valid .sql file
**Expected Result**: 
- File path shown in textbox
- Query content loaded into Query textbox

#### Test Case 7.2: Drag and Drop SQL File
1. Drag a .sql file from Windows Explorer
2. Drop onto Query textbox or anywhere on form
**Expected Result**: File content loaded into Query textbox

### 8. Execution Logs

#### Test Case 8.1: Log Filtering
1. Execute queries to generate log entries
2. Type text in "🔍 Search logs..." box
**Expected Result**: Only matching log rows displayed

#### Test Case 8.2: Export Logs
1. Generate some log entries
2. Click "Export"
3. Choose file location
**Expected Result**: Logs exported as CSV with timestamp in filename

#### Test Case 8.3: Clear Logs
1. Generate log entries
2. Click "Clear"
**Expected Result**: 
- All logs removed
- Total Rows Affected reset to 0
- Execution Time reset
- Statistics reset

#### Test Case 8.4: Context Menu Copy
1. Right-click on a log row
2. Select "Copy Row" or "Copy Cell"
**Expected Result**: Selected data copied to clipboard

### 9. Statistics Panel

#### Test Case 9.1: Success Counter
1. Execute successful queries
**Expected Result**: "✓ Success" counter increments, shown in green

#### Test Case 9.2: Error Counter
1. Execute failing queries
**Expected Result**: "✗ Errors" counter increments, shown in red

#### Test Case 9.3: Average Time
1. Execute multiple queries
**Expected Result**: "⏱ Avg Time" shows average execution time per database

### 10. UI Features

#### Test Case 10.1: Full Screen Mode
1. Launch application
**Expected Result**: Application starts maximized to full screen

#### Test Case 10.2: Collapse Connection Section
1. Click ▲ button in Connection Info section header
**Expected Result**: 
- Section collapses to minimal height
- Button changes to ▼
- Other sections adjust position

#### Test Case 10.3: Expand Connection Section
1. Click ▼ button (after collapsing)
**Expected Result**: 
- Section expands to full height (255px)
- Button changes back to ▲
- All fields visible again

#### Test Case 10.4: Cancel Execution
1. Start execution on multiple databases
2. Click "⏹ Cancel" button
**Expected Result**: 
- Execution stops
- "Execution was cancelled by user" info message in logs
- Partial results shown for completed databases

#### Test Case 10.5: Progress Bar
1. Execute query on multiple databases
**Expected Result**: Progress bar fills incrementally as each database completes

### 11. Data Persistence

#### Test Case 11.1: Connection Settings
1. Save connection settings
2. Close application
3. Reopen application
**Expected Result**: Connection settings loaded from DbConnectionSettings.json

#### Test Case 11.2: Profiles Persistence
1. Create profiles
2. Restart application
**Expected Result**: Profiles loaded from ConnectionProfiles.json

#### Test Case 11.3: Query History Persistence
1. Execute queries
2. Restart application
**Expected Result**: Last 20 queries loaded from QueryHistory.json

## Common Issues and Troubleshooting

### Connection Issues
- Verify PostgreSQL service is running: `services.msc` → PostgreSQL
- Check port number (default is 5432)
- Verify user permissions: `psql -U username -l`
- Check network connectivity if using remote host
- Firewall may be blocking port 5432

### Query Execution Issues
- Verify database pattern matches intended databases
- Check query syntax in a SQL client first
- Verify table exists in ALL target databases
- Check user permissions on all target databases
- Ensure @batchSize parameter is used correctly

### UI Issues
- Buttons not visible: Restart application (now fixed with updated heights)
- Application too small: Set to fullscreen manually (now starts maximized)
- Profile/History not loading: Check JSON files for corruption

### Performance Issues
- Large number of databases: Use more specific pattern
- Slow queries: Optimize SQL or reduce batch size
- High error rate: Check statistics panel and filter error logs

## Test Data Cleanup
```sql
-- Run in each test database
DROP TABLE IF EXISTS test_table;

-- Optional: Drop test databases
DROP DATABASE tenant_1;
DROP DATABASE tenant_2;
DROP DATABASE tenant_3;
```

## Configuration Files Location
- `DbConnectionSettings.json` - Connection settings
- `ConnectionProfiles.json` - Saved connection profiles
- `QueryHistory.json` - Recent query history

These files are created in the application's execution directory.

## Automated Tests
The project includes unit tests in `MultiDb.Tests` project:
- `UiTests.cs` - UI component tests
- `DbOperationsTests.cs` - Database operation tests
- `MSTestSettings.cs` - Test configuration

Run tests using:
```bash
dotnet test
```

## Tips for Effective Testing
1. Always test connection before executing queries
2. Start with SELECT queries to verify database matching
3. Use rollback for destructive operations when testing
4. Monitor statistics panel for execution patterns
5. Use search/filter in logs for debugging
6. Export logs before clearing for record-keeping
7. Save frequently-used connections as profiles
8. Utilize query history to avoid retyping

## Security Notes
- Passwords are stored in plain text in JSON files
- Files are saved locally in application directory
- Consider encrypting sensitive data for production use
- Do not commit JSON files to version control

## Application Features Summary
✅ Full-screen maximized UI
✅ Connection profile management
✅ Query history (last 20 queries)
✅ Regex pattern matching for databases
✅ Batch size parameter support
✅ Transaction rollback option
✅ Real-time execution statistics
✅ Progress tracking
✅ Log filtering and export
✅ Drag & drop SQL file support
✅ Keyboard shortcuts (Alt + hotkeys)
✅ Context menu clipboard operations