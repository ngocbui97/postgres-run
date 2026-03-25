using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Windows.Forms;

namespace MultiDb.Tests
{
    [TestClass]
    public class UiTests
    {
        private Form1? form;

        [TestInitialize]
        public void Setup()
 {
            form = new Form1();
        }

      [TestCleanup]
    public void Cleanup()
        {
         form?.Dispose();
    }

        [TestMethod]
        public void InitialFormState_HasCorrectDefaults()
        {
            // Assert form properties
            Assert.AreEqual(800, form!.Width);
 Assert.AreEqual(FormBorderStyle.Sizable, form.FormBorderStyle);
       Assert.AreEqual("MultiDb Query Executor", form.Text);
            Assert.AreEqual(FormStartPosition.CenterScreen, form.StartPosition);
            Assert.AreEqual(new Padding(10), form.Padding);

            // Check essential controls exist
  var txtQuery = form.GetType().GetField("txtQuery", 
        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
      .GetValue(form) as TextBox;
       var txtDbPattern = form.GetType().GetField("txtDbPattern", 
          System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
       .GetValue(form) as TextBox;
 var btnExecute = form.GetType().GetField("btnExecute", 
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
         .GetValue(form) as Button;
            var chkRollback = form.GetType().GetField("chkRollback", 
     System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
 .GetValue(form) as CheckBox;
            
        Assert.IsNotNull(txtQuery);
    Assert.IsNotNull(txtDbPattern);
          Assert.IsNotNull(btnExecute);
   Assert.IsNotNull(chkRollback);
        }

        [TestMethod]
        public void Execute_WithEmptyQuery_ShowsError()
        {
      // Arrange
       var btnExecute = form!.GetType().GetField("btnExecute", 
       System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(form) as Button;

     // Act
       btnExecute!.PerformClick();

            // Assert - Check error in logs
    var dgvLogs = form.GetType().GetField("dgvLogs", 
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(form) as DataGridView;

Assert.IsNotNull(dgvLogs);
            Assert.IsTrue(dgvLogs.Rows.Cast<DataGridViewRow>()
                .Any(r => r.Cells["Type"].Value.ToString() == "Error" && 
        r.Cells["Message"].Value.ToString()!.Contains("Query and DB pattern are required")));
      }

        [TestMethod]
        public void ClearLogs_RemovesAllEntries()
        {
            // Arrange - Add some log entries
         var method = form!.GetType().GetMethod("LogMessage", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      method!.Invoke(form, new object[] { "testdb", "Info", "Test message" });
          method.Invoke(form, new object[] { "testdb", "Info", "Another message" });

      var btnClearLogs = form.GetType().GetField("btnClearLogs", 
      System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
          .GetValue(form) as Button;
      var dgvLogs = form.GetType().GetField("dgvLogs", 
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
           .GetValue(form) as DataGridView;

            // Act
    btnClearLogs!.PerformClick();

            // Assert
          Assert.AreEqual(0, dgvLogs!.Rows.Count);
   }

        [TestMethod]
  public void BatchSize_HasValidDefaults()
        {
        // Arrange
            var numBatchSize = form!.GetType().GetField("numBatchSize", 
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
    .GetValue(form) as NumericUpDown;

          // Assert
            Assert.IsNotNull(numBatchSize);
         Assert.AreEqual(1, numBatchSize.Minimum);
    Assert.AreEqual(1000, numBatchSize.Maximum);
     Assert.AreEqual(10, numBatchSize.Value);
        }

 [TestMethod]
    public void PasswordBox_IsSecure()
      {
 // Arrange
var txtPassword = form!.GetType().GetField("txtPassword", 
   System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
       .GetValue(form) as TextBox;

            // Assert
  Assert.IsNotNull(txtPassword);
 Assert.IsTrue(txtPassword.UseSystemPasswordChar);
        }

        [TestMethod]
 public async Task BrowseButton_LoadsSqlFile()
        {
     // Arrange
            string testSql = "SELECT * FROM test_table;";
   string testFile = "test.sql";
     File.WriteAllText(testFile, testSql);

         try
  {
    var txtFile = form!.GetType().GetField("txtFile", 
         System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
         .GetValue(form) as TextBox;
        var txtQuery = form.GetType().GetField("txtQuery", 
     System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(form) as TextBox;

   // Simulate file selection
     txtFile!.Text = testFile;
      var btnBrowse = form.GetType().GetField("btnBrowse", 
        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
  .GetValue(form) as Button;

         // Act
         await Task.Run(() => btnBrowse!.PerformClick());

           // Assert
              Assert.AreEqual(testSql, txtQuery!.Text);
            }
            finally
    {
                if (File.Exists(testFile))
        {
        File.Delete(testFile);
       }
            }
     }
    }
}