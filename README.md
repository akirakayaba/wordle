# Wordle over gRPC

A console Wordle split into a word service, a game service and a client.

## Features

- A new word each day
- Six guesses with coloured letter feedback
- Guess validation
- Game statistics saved to JSON

## Tech stack

C#, .NET 9, gRPC, Protocol Buffers

## Getting started

Start each in its own terminal, in this order:

```bash
dotnet run --project WordServer
dotnet run --project WordleGameServer
dotnet run --project WordleGameClient
```
