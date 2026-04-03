using Grpc.Net.Client;
using WordleGameServer.Protos;
using Grpc.Core;

namespace WordleGameClient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            using var channel = GrpcChannel.ForAddress("http://localhost:5271"); // WordleGameServer port
            var client = new DailyWordle.DailyWordleClient(channel);

            Console.OutputEncoding = System.Text.Encoding.UTF8;
            DisplayBanner();

            bool playAgain = true;

            while (playAgain)
            {
                await PlayGame(client);

                Console.WriteLine();
                Console.Write("Play again? (y/n): ");
                string? input = Console.ReadLine()?.Trim().ToLower();
                playAgain = input == "y";
            }

            Console.WriteLine("\nThanks for playing! Goodbye.");
        }

        static void DisplayBanner()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("+-----------------+");
            Console.WriteLine("   W O R D L E D   ");
            Console.WriteLine("+-----------------+");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine("You have 6 chances to guess a 5-letter word.");
            Console.WriteLine("Each guess must be a valid 5-letter word.");
            Console.WriteLine();
            Console.WriteLine("After a guess, letters are marked:");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("  [*]");
            Console.ResetColor();
            Console.WriteLine(" = correct letter, correct position");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("  [?]");
            Console.ResetColor();
            Console.WriteLine(" = correct letter, wrong position");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write("  [x]");
            Console.ResetColor();
            Console.WriteLine(" = letter not in the word");
            Console.WriteLine();
        }

        static async Task PlayGame(DailyWordle.DailyWordleClient client)
        {
            
            using var call = client.Play();

            int guessNumber = 0;
            bool gameOver = false;
            bool gameWon = false;

            
            List<string> available = new List<string>
            {
                "a","b","c","d","e","f","g","h","i","j","k","l","m",
                "n","o","p","q","r","s","t","u","v","w","x","y","z"
            };
            List<string> included = new List<string>();
            List<string> excluded = new List<string>();

            
            PrintLetterSets(available, included, excluded);

            while (!gameOver && guessNumber < 6)
            {
                string guess = "";

                
                while (true)
                {
                    Console.Write($"\n({guessNumber + 1}): ");
                    guess = Console.ReadLine()?.Trim().ToLower() ?? "";

                    if (guess.Length != 5)
                    {
                        PrintError("Please enter exactly 5 letters.");
                        continue;
                    }

                    if (!guess.All(char.IsLetter))
                    {
                        PrintError("Only letters are allowed.");
                        continue;
                    }

                    
                    await call.RequestStream.WriteAsync(new GuessRequest { PlayerGuess = guess });

                    
                    if (!await call.ResponseStream.MoveNext())
                    {
                        PrintError("Connection lost.");
                        return;
                    }

                    var response = call.ResponseStream.Current;

                    if (!response.IsValidGuess)
                    {
                        PrintError($"'{guess}' is not a valid word. Try again.");
                        continue;
                    }

                 
                    guessNumber++;
                    available = new List<string>(response.AvailableLetters);
                    included = new List<string>(response.IncludedLetters);
                    excluded = new List<string>(response.ExcludedLetters);
                    gameOver = response.IsGameOver;
                    gameWon = response.IsWinner;

                    
                    PrintGuessResult(guess, response.LetterResults.ToList());

               
                    PrintLetterSets(available, included, excluded);

                    break; 
                }
            }

            
            await call.RequestStream.CompleteAsync();

          
            Console.WriteLine();
            if (gameWon)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"You win! You guessed the word in {guessNumber} guess{(guessNumber == 1 ? "" : "es")}!");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Game over! Better luck next time.");
            }
            Console.ResetColor();

           
            await DisplayStats(client);
        }

        static void PrintGuessResult(string guess, List<string> letterResults)
        {
            Console.Write("       ");
            for (int i = 0; i < guess.Length; i++)
            {
                string result = i < letterResults.Count ? letterResults[i] : "x";

                switch (result)
                {
                    case "*":
                        Console.ForegroundColor = ConsoleColor.Green;
                        break;
                    case "?":
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        break;
                    default:
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        break;
                }

                Console.Write($"[{result}]");
            }
            Console.ResetColor();
            Console.WriteLine();
        }

        static void PrintLetterSets(List<string> available, List<string> included, List<string> excluded)
        {
            Console.Write("Available: ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(available.Count > 0 ? string.Join(",", available) : "(none)");
            Console.ResetColor();

            if (included.Count > 0)
            {
                Console.Write("Included:  ");
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(string.Join(",", included));
                Console.ResetColor();
            }

            if (excluded.Count > 0)
            {
                Console.Write("Excluded:  ");
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine(string.Join(",", excluded));
                Console.ResetColor();
            }
        }

        static async Task DisplayStats(DailyWordle.DailyWordleClient client)
        {
            try
            {
                var stats = await client.GetStatsAsync(new Empty());

                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("Statistics");
                Console.WriteLine("----------");
                Console.ResetColor();

                Console.WriteLine($"Players:  {stats.TotalPlayers}");
                Console.WriteLine($"Winners:  {stats.WinPercent:F0}%");
                Console.WriteLine();
                Console.WriteLine("Guess Distribution...");

                for (int i = 0; i < stats.GuessDistribution.Count; i++)
                {
                    int count = stats.GuessDistribution[i];
                    string bar = new string('|', count);

                    Console.Write($"  {i + 1}: ");
                    if (count > 0)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write(bar);
                        Console.ResetColor();
                        Console.Write($" {count}");
                    }
                    else
                    {
                        Console.Write("0");
                    }
                    Console.WriteLine();
                }
            }
            catch (Exception ex)
            {
                PrintError($"Could not retrieve statistics: {ex.Message}");
            }
        }

        static void PrintError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ! {message}");
            Console.ResetColor();
        }
    }
}