using Xunit;

// Sem paralelização: as fixtures (partilhada "AeiApi" e a dedicada de
// rate limiting) passam a connection string à app via variáveis de
// ambiente de processo — com colecções paralelas uma podia ler a env
// da outra (contentor errado ou variável já limpa → host sem BD).
[assembly: CollectionBehavior(DisableTestParallelization = true)]
