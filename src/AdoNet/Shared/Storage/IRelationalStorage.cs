using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

#if CLUSTERING_ADONET
namespace Orleans.Clustering.AdoNet.Storage
#elif PERSISTENCE_ADONET
namespace Orleans.Persistence.AdoNet.Storage
#elif REMINDERS_ADONET
namespace Orleans.Reminders.AdoNet.Storage
#elif STREAMING_ADONET
namespace Orleans.Streaming.AdoNet.Storage
#elif GRAINDIRECTORY_ADONET
namespace Orleans.GrainDirectory.AdoNet.Storage
#elif TESTER_SQLUTILS
namespace Orleans.Tests.SqlUtils
#else
// 有意不使用默认命名空间，以便未定义某项内容时产生编译错误。
#endif
{
    /// <summary>
    /// 所有关系数据库的公共接口。
    /// </summary>
    /// <remarks>
    /// 查询是由提供程序配置提供的受信任 SQL 语句。使用
    /// <c>parameterProvider</c> 通过命令参数提供记录值和请求值。
    /// </remarks>
#if TESTER_SQLUTILS
    public interface IRelationalStorage
#else
    internal interface IRelationalStorage
#endif
    {
        /// <summary>
        /// 执行给定语句，主要用于 <em>SELECT</em> 语句。
        /// </summary>
        /// <typeparam name="TResult">结果类型。</typeparam>
        /// <param name="query">要执行的查询。</param>
        /// <param name="parameterProvider">向查询添加参数。参数的顺序及名称必须与查询中的定义一致。</param>
        /// <param name="selector">此函数将原始 <see cref="IDataRecord"/> 结果转换为 <see paramref="TResult"/> 类型，其中 <see cref="int"/> 参数为结果集编号。</param>
        /// <param name="commandBehavior">应使用的命令行为。默认为 <see cref="CommandBehavior.Default"/>。</param>
        /// <param name="cancellationToken">取消令牌。默认为 <see cref="CancellationToken.None"/>。</param>
        /// <returns><see paramref="query"/> 的结果对象列表。</returns>
        /// <example>此示例演示如何执行手工优化的数据库调用。
        /// <code>
        /// // 此结构体保存本示例的返回值。
        /// public struct Information
        /// {
        ///     public string TABLE_CATALOG { get; set; }
        ///     public string TABLE_NAME { get; set; }
        /// }
        ///
        /// // 此处定义了两个查询。也可以定义更多查询，此时
        /// // 通过结果集编号参数区分不同的结果集。此处使用的是
        /// // SELECT 语句，也可以使用其他类型的语句，甚至混合使用。
        /// IEnumerable&lt;Information&gt; ret =
        ///     await storage.ReadAsync&lt;Information&gt;("SELECT * FROM INFORMATION_SCHEMA.TABLES; SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @tp1", command =>
        /// {
        ///     // 按以下方式创建和添加参数。
        ///     // 参数创建方式与数据库供应商无关。
        ///     var tp1 = command.CreateParameter();
        ///     tp1.ParameterName = "tp1";
        ///     tp1.Value = "some test value";
        ///     tp1.DbType = DbType.String;
        ///     tp1.Direction = ParameterDirection.Input;
        ///     command.Parameters.Add(tp1);
        ///
        ///     // 选择器用于读取结果集中的数据。本例有两个结构相同的
        ///     // 结果集，因此选择器无需判断当前是哪个结果集，可以
        ///     // 按惯例用下划线（_）标记未使用的参数。
        /// }, (selector, resultSetCount) =>
        ///    {
        ///        // 每返回一行就调用此函数一次，因此最终结果为
        ///        //IEnumerable&lt;Information&gt;.
        ///        return new Information
        ///        {
        ///            TABLE_CATALOG = selector.GetValueOrDefault&lt;string&gt;("TABLE_CATALOG"),
        ///            TABLE_NAME = selector.GetValueOrDefault&lt;string&gt;("TABLE_NAME")
        ///        }
        ///}).ConfigureAwait(continueOnCapturedContext: false);
        /// </code>
        /// </example>
        Task<IEnumerable<TResult>> ReadAsync<TResult>(string query, Action<IDbCommand>? parameterProvider, Func<IDataRecord, int, CancellationToken, Task<TResult>> selector, CommandBehavior commandBehavior = CommandBehavior.Default, CancellationToken cancellationToken = default);

        /// <summary>
        /// 执行给定语句，主要用于 <em>INSERT</em>、<em>UPDATE</em>、<em>DELETE</em> 或 <em>DDL</em> 查询。
        /// </summary>
        /// <param name="query">要执行的查询。</param>
        /// <param name="parameterProvider">向查询添加参数。参数名称必须与查询中的定义一致。</param>
        /// <param name="commandBehavior">应使用的命令行为。默认为 <see cref="CommandBehavior.Default"/>。</param>
        /// <param name="cancellationToken">取消令牌。默认为 <see cref="CancellationToken.None"/>。</param>
        /// <returns>受影响的行数。</returns>
        /// <example>此示例演示如何执行手工优化的数据库调用。
        /// <code>
        /// // 执行查询比读取查询简单，因为它只在能够取得计数时返回
        /// // 受影响的行数。
        /// var query = ""IF NOT EXISTS(SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = N'Test') CREATE TABLE Test(Id INT PRIMARY KEY IDENTITY(1, 1) NOT NULL);"
        /// int affectedRowsCount = await storage.ExecuteAsync(query, command =>
        /// {
        ///     // 此处没有参数。需要时可按读取查询的方式添加。
        ///     // 此操作只返回受影响的行数，因此
        ///     // 无需提供读取结果的逻辑。
        /// }).ConfigureAwait(continueOnCapturedContext: false);
        /// </code>
        /// </example>
        Task<int> ExecuteAsync(string query, Action<IDbCommand>? parameterProvider, CommandBehavior commandBehavior = CommandBehavior.Default, CancellationToken cancellationToken = default);

        /// <summary>
        /// 底层数据库的已知固定名称（invariant name）。
        /// </summary>
        string InvariantName { get; }

        /// <summary>
        /// 用于连接数据库的连接字符串。
        /// </summary>
        string ConnectionString { get; }
    }
}
