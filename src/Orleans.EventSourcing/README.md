<a id="microsoft-orleans-event-sourcing"></a>

# Microsoft Orleans 事件溯源

<a id="introduction"></a>

## 简介
Microsoft Orleans 事件溯源提供实现事件溯源 Grain 的支持。事件溯源是一种将状态变更记录为事件序列而非仅存储当前状态的模式。它提供完整的变更历史，并支持事件重放、时态查询及更稳健的审计等功能。

<a id="getting-started"></a>

## 入门
要使用此包，请通过 NuGet 安装：

```shell
dotnet add package Microsoft.Orleans.EventSourcing
```

<a id="example---creating-an-event-sourced-grain"></a>

## 示例 - 创建事件溯源 Grain

```csharp
using Orleans;
using Orleans.EventSourcing;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

// 定义 Grain 状态和事件
namespace BankAccount;

public class BankAccountState
{
    public decimal Balance { get; set; }
    public string AccountHolder { get; set; }
    public int Version { get; set; }
}

public class DepositEvent
{
    public decimal Amount { get; set; }
}

public class WithdrawalEvent
{
    public decimal Amount { get; set; }
}

// Grain 接口
public interface IBankAccountGrain : IGrainWithStringKey
{
    Task<decimal> GetBalance();
    Task Deposit(decimal amount);
    Task Withdraw(decimal amount);
    Task<IReadOnlyList<object>> GetHistory();
}

// 使用 JournaledGrain 实现事件溯源 Grain
public class BankAccountGrain : JournaledGrain<BankAccountState, object>, IBankAccountGrain
{
    public async Task<decimal> GetBalance()
    {
        // 根据事件日志自动还原状态
        return State.Balance;
    }

    public async Task Deposit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Deposit amount must be positive");

        // 记录事件，随后将其持久化并应用到状态
        RaiseEvent(new DepositEvent { Amount = amount });
        
        // 确认事件已持久化
        await ConfirmEvents();
    }

    public async Task Withdraw(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Withdrawal amount must be positive");
            
        if (State.Balance < amount)
            throw new InvalidOperationException("Insufficient funds");

        // 记录事件
        RaiseEvent(new WithdrawalEvent { Amount = amount });
        
        // 确认事件已持久化
        await ConfirmEvents();
    }

    public Task<IReadOnlyList<object>> GetHistory()
    {
        // 返回完整的事件历史
        return Task.FromResult<IReadOnlyList<object>>(RetrieveConfirmedEvents(0, Version).ToList());
    }

    // 根据事件更新状态的事件处理程序
    protected override void ApplyEvent(object @event)
    {
        switch (@event)
        {
            case DepositEvent deposit:
                State.Balance += deposit.Amount;
                break;
                
            case WithdrawalEvent withdrawal:
                State.Balance -= withdrawal.Amount;
                break;
        }
    }
}
```

<a id="example---configuring-event-sourcing-with-storage"></a>

## 示例 - 为事件溯源配置存储

```csharp
using Microsoft.Extensions.Hosting;
using Orleans.Configuration;
using Orleans.Hosting;
using Orleans.EventSourcing;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

var builder = Host.CreateApplicationBuilder(args)
    .UseOrleans(siloBuilder =>
    {
        siloBuilder
            .UseLocalhostClustering()
            // 为事件溯源配置日志一致性提供程序
            .AddLogStorageBasedLogConsistencyProvider("LogStorage")
            // 配置用于保存事件的存储提供程序
            .AddMemoryGrainStorage("PubSubStore")
            .ConfigureServices(services =>
            {
                // 配置默认日志一致性提供程序
                services.Configure<JournaledGrainOptions>(options =>
                {
                    options.DefaultLogConsistencyProvider = "LogStorage";
                });
            });
    });

var host = builder.Build();
await host.StartAsync();

// 获取 Grain 引用并调用它
var client = host.Services.GetRequiredService<IClusterClient>();
var bankAccount = client.GetGrain<IBankAccountGrain>("account-123");

// 调用 Grain 方法
await bankAccount.Deposit(100);
await bankAccount.Withdraw(25);
var balance = await bankAccount.GetBalance();

// 输出结果
Console.WriteLine($"Account balance: ${balance}");

var history = await bankAccount.GetHistory();
Console.WriteLine($"Transaction history: {history.Count} events");

// 保持宿主运行，直到应用关闭
await host.WaitForShutdownAsync();
```

<a id="documentation"></a>

## 文档
有关更全面的文档，请参阅：
- [Microsoft Orleans 文档](https://dotnet.github.io/orleans/docs/)
- [事件溯源概述](https://dotnet.github.io/orleans/docs/grains/event-sourcing/)
- [JournaledGrain 基础知识](https://dotnet.github.io/orleans/docs/grains/event-sourcing/journaledgrain-basics/)
- [复制实例](https://dotnet.github.io/orleans/docs/grains/event-sourcing/replicated-instances/)
- [日志一致性提供程序](https://dotnet.github.io/orleans/docs/grains/event-sourcing/log-consistency-providers/)

<a id="feedback--contributing"></a>

## 反馈与贡献
- 如果遇到问题或希望提供反馈，请[在 GitHub 上创建 Issue](https://github.com/dotnet/orleans/issues)
- 加入我们的 [Discord](https://aka.ms/orleans-discord) 社区
- 关注 Twitter 上的 [@msftorleans](https://twitter.com/msftorleans) 账号，获取 Orleans 公告
- 欢迎贡献！请阅读我们的[贡献指南](https://github.com/dotnet/orleans/blob/main/CONTRIBUTING.md)
- 本项目采用 [MIT 许可证](https://github.com/dotnet/orleans/blob/main/LICENSE)