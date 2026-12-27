using CodeRules.Analyzers;

namespace CodeRules.Tests.Analyzers;

public class ChainedClientCallAnalyzerTests
{
    [Test]
    [Arguments("factory.ClientFor<Client>().[|Send|]();")]
    [Arguments("factory.CreateClient().[|Send|]();")]
    [Arguments("factory.Build().CreateClient().[|Send|]();")]
    public async Task CallOnNewClient_IsReported(string statements) => await RunAsync(statements);

    [Test]
    [Arguments("""
        var client = factory.ClientFor<Client>();
        client.Send();
        """)]
    [Arguments("var client = factory.Build().CreateClient();")]
    public async Task CallOnVariableOrOnFactory_IsNotReported(string statements) => await RunAsync(statements);

    private static Task RunAsync(string statements) => AnalyzerCheck<ChainedClientCallAnalyzer>.RunAsync($$"""
        public class Client
        {
            public void Send() { }
        }

        public class Factory
        {
            public Factory Build() => this;

            public Client CreateClient() => new Client();

            public T ClientFor<T>() where T : new() => new T();
        }

        public class Example
        {
            public void Method(Factory factory)
            {
                {{statements}}
            }
        }
        """);
}
