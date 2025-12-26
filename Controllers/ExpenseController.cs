using ExpenseTracker.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using Rotativa;
using System.Threading.Tasks;


public class ExpensesController : Controller
{
    string connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;

    [HttpGet]
    public async Task<JsonResult> GetAll()
    {
        try
        {
            var expenses = new List<Expense>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT * FROM Expenses ORDER BY Date DESC";
                SqlCommand cmd = new SqlCommand(query, conn);

                await conn.OpenAsync();
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        expenses.Add(new Expense
                        {
                            Id = (int)reader["Id"],
                            Title = reader["Title"].ToString(),
                            Category = reader["Category"].ToString(),
                            Amount = (decimal)reader["Amount"],
                            Date = (DateTime)reader["Date"]
                        });
                    }
                }
            }

            return Json(expenses, JsonRequestBehavior.AllowGet);
        }
        catch (SqlException ex)
        {
            // Optional: custom message for DB errors
            return Json(new { success = false, message = "Database error occurred" });
        }
       
    }


    [HttpPost]
    public async Task<JsonResult> Add(Expense exp)
    {
        
            int x = 0;
            int y = 5 / x; // DivideByZeroException

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "INSERT INTO Expenses (Title, Category, Amount, Date) VALUES (@Title, @Category, @Amount, @Date)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Title", exp.Title);
                cmd.Parameters.AddWithValue("@Category", exp.Category);
                cmd.Parameters.AddWithValue("@Amount", exp.Amount);
                cmd.Parameters.AddWithValue("@Date", exp.Date);
                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();
            }
            return Json(new { success = true });
        
       
            // Optional: custom message for DB errors
            return Json(new { success = false, message = "Database error occurred" });
       
        
    }

    [HttpPost]
    public async Task<JsonResult> Update(Expense exp)
    {
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            string query = @"UPDATE Expenses 
                         SET Title=@Title, Category=@Category, Amount=@Amount, Date=@Date 
                         WHERE Id=@Id";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Title", exp.Title);
            cmd.Parameters.AddWithValue("@Category", exp.Category);
            cmd.Parameters.AddWithValue("@Amount", exp.Amount);
            cmd.Parameters.AddWithValue("@Date", exp.Date);
            cmd.Parameters.AddWithValue("@Id", exp.Id);

            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }
        return Json(new { success = true });
    }

    [HttpGet]
    public async Task<JsonResult> GetFiltered(DateTime? startDate, DateTime? endDate)
    {
        var expenses = new List<Expense>();
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            string query = "SELECT * FROM Expenses WHERE 1=1";

            if (startDate.HasValue)
                query += " AND Date >= @StartDate";
            if (endDate.HasValue)
                query += " AND Date <= @EndDate";

            query += " ORDER BY Date DESC";

            SqlCommand cmd = new SqlCommand(query, conn);

            if (startDate.HasValue) cmd.Parameters.AddWithValue("@StartDate", startDate.Value);
            if (endDate.HasValue) cmd.Parameters.AddWithValue("@EndDate", endDate.Value);

            await conn.OpenAsync();
            
            using (var reader = await cmd.ExecuteReaderAsync())
            { 
            while (await reader.ReadAsync())
            {
                expenses.Add(new Expense
                {
                    Id = (int)reader["Id"],
                    Title = reader["Title"].ToString(),
                    Category = reader["Category"].ToString(),
                    Amount = (decimal)reader["Amount"],
                    Date = (DateTime)reader["Date"]
                });
            }
            }
        }
        return Json(expenses, JsonRequestBehavior.AllowGet);
    }


    [HttpPost]
    public async Task<JsonResult> Delete(int id)
    {
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            string query = "DELETE FROM Expenses WHERE Id=@Id";
            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }
        return Json(new { success = true });
    }

    public ActionResult Test()
    {
        throw new Exception("Boom");
    }


    public async Task<ActionResult> DownloadInvoice(int id)
    {
        Expense expense = null;

        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            string query = "SELECT * FROM Expenses WHERE Id = @Id";
            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            await conn.OpenAsync();

            using (var reader = await cmd.ExecuteReaderAsync())
            { 

            if (await reader.ReadAsync())
            {
                expense = new Expense
                {
                    Id = (int)reader["Id"],
                    Title = reader["Title"].ToString(),
                    Category = reader["Category"].ToString(),
                    Amount = (decimal)reader["Amount"],
                    Date = (DateTime)reader["Date"]
                };
            }
            }
        }

        if (expense == null)
            return HttpNotFound();

        // Generate PDF using Rotativa
        return new ViewAsPdf("Invoice", expense)
        {
            FileName = $"Invoice_{expense.Id}.pdf",
            PageSize = Rotativa.Options.Size.A4,
            PageOrientation = Rotativa.Options.Orientation.Portrait,
            PageMargins = new Rotativa.Options.Margins(10, 10, 10, 10)
        };
    }
}
