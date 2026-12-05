<a id="microsoft-orleans-sdk"></a>

# Microsoft Orleans SDK

<a id="introduction"></a>

## 简介
Microsoft Orleans SDK 是包含构建 Orleans 应用程序所需全部组件的元包。它同时提供客户端与服务器功能，便于入门，无需分别引用各个包。

<a id="getting-started"></a>

## 入门
要使用此包，请通过 NuGet 安装：

```shell
dotnet add package Microsoft.Orleans.Sdk
```

<a id="example---creating-a-grain-interface-and-implementation"></a>

## 示例 - 创建 Grain 接口与实现

```csharp
// 定义 Grain 接口
public interface IHelloGrain : IGrainWithStringKey
{
    Task<string> SayHello(string greeting);
}

// 实现 Grain 接口
public class HelloGrain : Grain, IHelloGrain
{
    public Task<string> SayHello(string greeting)
    {
        return Task.FromResult($"Hello, {greeting}!");
    }
}
```

<a id="example---configuring-an-orleans-application"></a>

## 示例 - 配置 Orleans 应用程序

```csharp
using Microsoft.Extensions.Hosting;
using Orleans.Configuration;
using Orleans.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
namespace ExampleGrains;

// 创建宿主
var builder = Host.CreateApplicationBuilder(args)
    .UseOrleans(siloBuilder =>
    {
        siloBuilder
            .UseLocalhostClustering();
    });

// 启动宿主
var host = builder.Build();
await host.StartAsync();

// 获取 Grain 引用并调用它
var client = host.Services.GetRequiredService<IClusterClient>();
var grain = client.GetGrain<IHelloGrain>("user123");
var response = await grain.SayHello("World");

// 输出结果
Console.WriteLine($"Grain response: {response}");

// 保持宿主运行，直到应用关闭
await host.WaitForShutdownAsync();
```

<a id="documentation"></a>

## 文档
有关更全面的文档，请参阅：
- [Microsoft Orleans 文档](https://dotnet.github.io/orleans/docs/)
- [Orleans 入门](https://dotnet.github.io/orleans/docs/tutorials-and-samples/hello-world/)
- [Grain](https://dotnet.github.io/orleans/docs/grains/)
- [Orleans 配置指南](https://dotnet.github.io/orleans/docs/host/configuration-guide/)

<a id="feedback--contributing"></a>

## 反馈与贡献
- 如果遇到问题或希望提供反馈，请[在 GitHub 上创建 Issue](https://github.com/dotnet/orleans/issues)
- 加入我们的 [Discord](https://aka.ms/orleans-discord) 社区
- 关注 Twitter 上的 [@msftorleans](https://twitter.com/msftorleans) 账号，获取 Orleans 公告
- 欢迎贡献！请阅读我们的[贡献指南](https://github.com/dotnet/orleans/blob/main/CONTRIBUTING.md)
- 本项目采用 [MIT 许可证](https://github.com/dotnet/orleans/blob/main/LICENSE)