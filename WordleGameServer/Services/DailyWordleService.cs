using Grpc.Core;
using Grpc.Net.Client;
using WordleGameServer.Protos;
using WordServer.Protos;

namespace WordleGameServer.Services
{
	public class DailyWordleService : DailyWordle.DailyWordleBase
	{
		private readonly GetWord.GetWordClient _wordClient;
        private static readonly string statsFilePath = "gamestats.json";
        private static readonly Mutex fileMutex = new Mutex();

        public DailyWordleService()
        {
            var channel = GrpcChannel.ForAddress("http://localhost:5294"); // WordServer port
            _wordClient = new GetWord.GetWordClient(channel);
        }

        public override async Task Play(IAsyncStreamReader<GuessRequest> requestStream,
            IServerStreamWriter<GuessResponse> responseStream,
            ServerCallContext context)
        {
            var wordResponse = await _wordClient.GetDailyWordAsync(new WordServer.Protos.Empty());
            string wordToGuess = wordResponse.Word;

            int guessCount = 0;
            bool gameWon = false;
            List<string> available = new List<string>
{
    "a","b","c","d","e","f","g","h","i","j","k","l","m",
    "n","o","p","q","r","s","t","u","v","w","x","y","z"
};
            List<string> included = new List<string>();
            List<string> excluded = new List<string>();

            while (await requestStream.MoveNext())
            {
                string guess = requestStream.Current.PlayerGuess;
                bool isValidGuess = false;

                var validateResponse = await _wordClient.ValidateWordAsync(new WordToValidate { WordToVali = guess });
                isValidGuess = validateResponse.Valid;
                if (!isValidGuess)
                {
                    await responseStream.WriteAsync(new GuessResponse
                    {
                        IsValidGuess = false
                    });
                }
                else
                {

                    Dictionary<char, int> matches = new Dictionary<char, int>();
                    foreach (char c in "abcdefghijklmnopqrstuvwxyz")
                        matches[c] = 0;

                    guessCount++;

                    // 1. Build the letterResults array
                    string[] letterResults = new string[5];

                    // 2. Check correct positions first (* )
                    for (int i = 0; i < wordToGuess.Length; i++)
                    {
                        if (wordToGuess[i] == guess[i])
                        {
                            letterResults[i] = "*";
                            matches[guess[i]]++;

                        }

                    }
                    // 3. Check wrong positions (?)
                    // 3. Check wrong positions (?)
                    for (int i = 0; i < wordToGuess.Length; i++)
                    {
                        if (letterResults[i] == "*") continue; // already correct, skip

                        char letter = guess[i];

                        if (!wordToGuess.Contains(letter))
                        {
                            letterResults[i] = "x";
                        }
                        else if (matches[letter] < wordToGuess.Count(c => c == letter))
                        {
                            letterResults[i] = "?";
                            matches[letter]++;
                        }
                        else
                        {
                            letterResults[i] = "x";
                        }
                    }


                    // 5. Update available, included, excluded lists
                    for (int i = 0; i < guess.Length; i++)
                    {
                        string letter = guess[i].ToString();

                        if (letterResults[i] == "x")
                        {
                            if (available.Contains(letter))
                            {
                                available.Remove(letter);
                                excluded.Add(letter);
                            }
                        }
                        else // * or ?
                        {
                            if (available.Contains(letter))
                            {
                                available.Remove(letter);
                                included.Add(letter);
                            }
                        }
                    }
                    // 6. Check if won

                    // 6. Check if won
                    gameWon = letterResults.All(r => r == "*");
                    bool isGameOver = gameWon || guessCount == 6;

                    // 7. Send response
                    await responseStream.WriteAsync(new GuessResponse
                    {
                        IsGameOver = isGameOver,
                        IsWinner = gameWon,
                        IsValidGuess = true,
                        AvailableLetters = { available },
                        IncludedLetters = { included },
                        ExcludedLetters = { excluded },
                        LetterResults = { letterResults }
                    });

                    // 8. Break if game over
                    if (isGameOver) break;

                }

            }
            Helper.UpdateStats(gameWon, guessCount, fileMutex, statsFilePath);
        }

        public override Task<GameStats> GetStats(WordleGameServer.Protos.Empty request, ServerCallContext context)
        {
            fileMutex.WaitOne();

            try
            {
                var stats = Helper.ReadStats(statsFilePath);

                double winPercent = stats.totalPlayer == 0
                    ? 0
                    : (double)stats.totalWinners / stats.totalPlayer * 100;

                var response = new GameStats
                {
                    TotalPlayers = stats.totalPlayer,
                    WinPercent = winPercent
                    
                };

                response.GuessDistribution.AddRange(stats.GuessDistribution.ToList());

                return Task.FromResult(response);
            }
            finally
            {
                fileMutex.ReleaseMutex();
            }
        }
    }
}