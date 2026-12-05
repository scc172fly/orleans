<a id="microsoft-orleans-transactions-for-azure-storage"></a>

# Microsoft Orleans 的 Azure Storage 事务提供程序

<a id="introduction"></a>

## 简介
Microsoft Orleans 的 Azure Storage 事务提供程序提供了将 Orleans 事务日志存储于 Azure Storage 的基础设施。此包允许 Orleans 应用程序使用 Azure Storage 作为事务日志后端存储，实现跨多个 Grain 调用的 ACID 事务。

<a id="getting-started"></a>

## 入门
通过 NuGet 安装此包：

```shell
dotnet add package Microsoft.Orleans.Transactions.AzureStorage
```

<a id="example---configuring-azure-storage-for-transactions"></a>

## 示例：配置 Azure Storage 事务
```csharp
using Microsoft.Extensions.Hosting;
using Orleans.Configuration;
using Orleans.Hosting;
using Orleans.Transactions;

var builder = Host.CreateApplicationBuilder(args)
    .UseOrleans(siloBuilder =>
    {
        siloBuilder
            .UseLocalhostClustering()
            // 启用事务
            .AddAzureTableTransactionalStateStorage(
                name: "TransactionStore",
                configureOptions: options =>
                {
                    options.ConnectionString = "YOUR_AZURE_STORAGE_CONNECTION_STRING";
                })
            .UseTransactions();
    });

// 运行宿主
await builder.RunAsync();
```

<a id="example---using-transactions-in-grains"></a>

## 示例：在 Grain 中使用事务
```csharp
// 具有事务状态的 Grain
public class MyTransactionalGrain : Grain, IMyTransactionalGrain
{
    private readonly ITransactionalState<MyState> _state;

    // 注入事务状态
    public MyTransactionalGrain(
        [TransactionalState("state", "TransactionStore")]
        ITransactionalState<MyState> state)
    {
        _state = state;
    }

    // 执行事务的方法
    [Transaction(TransactionOption.Create)]
    public async Task Transfer(string otherGrainKey, int amount)
    {
        // 在事务中读取本 Grain 的状态
        var myState = await _state.PerformRead(state => state);
        
        // 确认余额充足
        if (myState.Balance < amount)
            throw new InvalidOperationException("Insufficient funds");
            
        // 在事务中更新本 Grain 的状态
        await _state.PerformUpdate(s => s.Balance -= amount);
        
        // 在同一事务中调用另一个 Grain
        var otherGrain = GrainFactory.GetGrain<IMyTransactionalGrain>(otherGrainKey);
        await otherGrain.Deposit(amount);
    }

    // 参与事务的方法
    [Transaction(TransactionOption.Join)]
    public Task Deposit(int amount)
    {
        // 在加入的事务中更新状态
        return _state.PerformUpdate(s => s.Balance += amount);
    }

    // 事务中的读取操作
    [Transaction(TransactionOption.CreateOrJoin)]
    public Task<int> GetBalance()
    {
        return _state.PerformRead(s => s.Balance);
    }
}

// 状态类

public class MyState
{
    public int Balance { get; set; }
}
```

<a id="documentation"></a>

## 文档
有关更详细的文档，请参阅：
- [Microsoft Orleans 文档](https://dotnet.github.io/orleans/docs/)
- [事务](https://dotnet.github.io/orleans/docs/grains/transactions/)

<a id="feedback--contributing"></a>

## 反馈与贡献
- 如果遇到问题或希望提供反馈，请[在 GitHub 上提交 Issue](https://github.com/dotnet/orleans/issues)。
- 欢迎加入我们的 [Discord](https://aka.ms/orleans-discord) 社区。
- 关注 Twitter 账号 [@msftorleans](https://twitter.com/msftorleans)，获取 Orleans 公告。
- 欢迎参与贡献！请先阅读[贡献指南](https://github.com/dotnet/orleans/blob/main/CONTRIBUTING.md)。
- 本项目采用 [MIT 许可证](https://github.com/dotnet/orleans/blob/main/LICENSE)。