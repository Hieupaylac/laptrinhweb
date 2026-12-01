using Microsoft.Data.SqlClient;
using Dapper;

namespace website.Data
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("ShopDB")
                ?? throw new Exception("Không tìm thấy chuỗi kết nối ShopDB");
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        // Generic query trả về danh sách
        public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? param = null)
        {
            using var conn = GetConnection();
            return await conn.QueryAsync<T>(sql, param);
        }

        // Query trả về 1 bản ghi
        public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null)
        {
            using var conn = GetConnection();
            return await conn.QueryFirstOrDefaultAsync<T>(sql, param);
        }

        // Execute (INSERT, UPDATE, DELETE)
        public async Task<int> ExecuteAsync(string sql, object? param = null)
        {
            using var conn = GetConnection();
            return await conn.ExecuteAsync(sql, param);
        }

        // Query trả về scalar (ví dụ: COUNT, MAX)
        public async Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null)
        {
            using var conn = GetConnection();
            return await conn.ExecuteScalarAsync<T>(sql, param);
        }
    }
}
