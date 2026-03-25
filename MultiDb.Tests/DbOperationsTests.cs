using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Npgsql;
using System.Data;

namespace MultiDb.Tests
{
    [TestClass]
  public class DbOperationsTests
    {
        private Form1? form;
        private Mock<NpgsqlConnection>? mockConnection;
    private Mock<NpgsqlCommand>? mockCommand;
        private Mock<NpgsqlTransaction>? mockTransaction;

        [TestInitialize]
 public void Setup()
     {
            form = new Form1();
            mockConnection = new Mock<NpgsqlConnection>();
    mockCommand = new Mock<NpgsqlCommand>();
     mockTransaction = new Mock<NpgsqlTransaction>();
        }

        [TestCleanup]
        public void Cleanup()
        {
            form?.Dispose();
   }

    [TestMethod]
   public async Task ExecuteQueryOnDatabase_SuccessfulExecution()
        {
   // Arrange
            string dbName = "testdb";
  string query = "UPDATE test_table SET name = 'updated'";
        bool rollbackOnError = false;
            int affectedRows = 5;

            mockConnection!.Setup(c => c.OpenAsync(It.IsAny<CancellationToken>()))
       .Returns(Task.CompletedTask);

        mockConnection.Setup(c => c.BeginTransactionAsync(It.IsAny<CancellationToken>()))
      .ReturnsAsync(mockTransaction!.Object);

  mockCommand!.Setup(c => c.ExecuteNonQueryAsync(It.IsAny<CancellationToken>()))
       .ReturnsAsync(affectedRows);

    // Act
   var method = form!.GetType().GetMethod("ExecuteQueryOnDatabaseAsync", 
           System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

await (method!.Invoke(form, new object[] { dbName, query, rollbackOnError }) as Task)!;

            // Assert - Check logs for success message
     var dgvLogs = form.GetType().GetField("dgvLogs", 
          System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
          .GetValue(form) as DataGridView;

    Assert.IsNotNull(dgvLogs);
            Assert.IsTrue(dgvLogs.Rows.Cast<DataGridViewRow>()
       .Any(r => r.Cells["Type"].Value.ToString() == "Success" && 
    r.Cells["Database"].Value.ToString() == dbName));
        }

        [TestMethod]
  public async Task ExecuteQueryOnDatabase_WithError_AndRollback()
    {
            // Arrange
   string dbName = "testdb";
            string query = "INVALID SQL";
    bool rollbackOnError = true;

            mockConnection!.Setup(c => c.OpenAsync(It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

            mockConnection.Setup(c => c.BeginTransactionAsync(It.IsAny<CancellationToken>()))
       .ReturnsAsync(mockTransaction!.Object);

   mockCommand!.Setup(c => c.ExecuteNonQueryAsync(It.IsAny<CancellationToken>()))
           .ThrowsAsync(new PostgresException("42601", "syntax error", "message", "detail"));

    mockTransaction.Setup(t => t.RollbackAsync(It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

      // Act
            var method = form!.GetType().GetMethod("ExecuteQueryOnDatabaseAsync", 
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    await (method!.Invoke(form, new object[] { dbName, query, rollbackOnError }) as Task)!;

   // Assert - Check logs for error and rollback messages
          var dgvLogs = form.GetType().GetField("dgvLogs", 
       System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
     .GetValue(form) as DataGridView;

     Assert.IsNotNull(dgvLogs);
      var rows = dgvLogs.Rows.Cast<DataGridViewRow>();
 Assert.IsTrue(rows.Any(r => r.Cells["Type"].Value.ToString() == "Error"));
        Assert.IsTrue(rows.Any(r => r.Cells["Message"].Value.ToString()!.Contains("rolled back")));
        }

     [TestMethod]
        public async Task ExecuteQueryOnDatabase_WithError_NoRollback()
   {
   // Arrange
  string dbName = "testdb";
        string query = "INVALID SQL";
      bool rollbackOnError = false;

            mockConnection!.Setup(c => c.OpenAsync(It.IsAny<CancellationToken>()))
 .Returns(Task.CompletedTask);

     mockConnection.Setup(c => c.BeginTransactionAsync(It.IsAny<CancellationToken>()))
    .ReturnsAsync(mockTransaction!.Object);

     mockCommand!.Setup(c => c.ExecuteNonQueryAsync(It.IsAny<CancellationToken>()))
 .ThrowsAsync(new PostgresException("42601", "syntax error", "message", "detail"));

    mockTransaction.Setup(t => t.CommitAsync(It.IsAny<CancellationToken>()))
    .Returns(Task.CompletedTask);

            // Act
        var method = form!.GetType().GetMethod("ExecuteQueryOnDatabaseAsync", 
           System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            await (method!.Invoke(form, new object[] { dbName, query, rollbackOnError }) as Task)!;

    // Assert - Check logs for error but no rollback messages
     var dgvLogs = form.GetType().GetField("dgvLogs", 
       System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
  .GetValue(form) as DataGridView;

    Assert.IsNotNull(dgvLogs);
            var rows = dgvLogs.Rows.Cast<DataGridViewRow>();
       Assert.IsTrue(rows.Any(r => r.Cells["Type"].Value.ToString() == "Error"));
   Assert.IsTrue(rows.Any(r => r.Cells["Message"].Value.ToString()!.Contains("committed despite error")));
      }

   [TestMethod]
        public void SaveConnectionSettings_CreatesJsonFile()
        {
    // Arrange
  const string testHost = "testhost";
    const string testUser = "testuser";
   const string testPassword = "testpass";
    const string testPort = "5433";

            // Set the textbox values through reflection
            var txtHost = form!.GetType().GetField("txtHost", 
       System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
    .GetValue(form) as TextBox;
    var txtUser = form!.GetType().GetField("txtUser", 
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
   .GetValue(form) as TextBox;
            var txtPassword = form!.GetType().GetField("txtPassword", 
     System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
      .GetValue(form) as TextBox;
            var txtPort = form!.GetType().GetField("txtPort", 
           System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
      .GetValue(form) as TextBox;

        txtHost!.Text = testHost;
    txtUser!.Text = testUser;
    txtPassword!.Text = testPassword;
  txtPort!.Text = testPort;

            try
        {
      // Act
         var method = form.GetType().GetMethod("BtnSaveConn_Click", 
          System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
           method!.Invoke(form, new object[] { null!, EventArgs.Empty });

        // Assert
      Assert.IsTrue(File.Exists("DbConnectionSettings.json"));
      string json = File.ReadAllText("DbConnectionSettings.json");
         Assert.IsTrue(json.Contains(testHost));
  Assert.IsTrue(json.Contains(testUser));
    Assert.IsTrue(json.Contains(testPassword));
      Assert.IsTrue(json.Contains(testPort));
            }
     finally
            {
     // Cleanup
         if (File.Exists("DbConnectionSettings.json"))
          {
      File.Delete("DbConnectionSettings.json");
    }
        }
     }
    }
}