namespace WordleGameServer.Services
{
    public static class Helper/*an Helper class to dooo the stats functions*/
    {
        /*reads from the json file*/
        public static Stats ReadStats(string _filepath)
        {
            if (!File.Exists(_filepath)) return new Stats();

            string json = File.ReadAllText(_filepath);
            var stats = System.Text.Json.JsonSerializer.Deserialize<Stats>(json) ?? new Stats();

            // If the stored date is not today, reset everything
            if (stats.Date != DateTime.Today.ToString("yyyy-MM-dd"))
            {
                return new Stats(); // fresh stats with today's date
            }

            return stats;
        }
        /*writes to the json*/
        public static void WriteStats(Stats _stats, string statsFilePath) {
            string json = System.Text.Json.JsonSerializer.Serialize(_stats, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(statsFilePath, json);
        }
        /*updates the game using MUTEX(to prevent deadlock)*/
        public static void UpdateStats(bool gameWon, int guessCount, Mutex fileMutex, string _filepath) { 
            fileMutex.WaitOne();/*locks the current thread*/
            try
            {
                var stats = ReadStats(_filepath);
                stats.totalPlayer++;

                if (gameWon) {
                    stats.totalWinners++;

                    if (guessCount >= 1 && guessCount <= 6)
                    {
                        stats.GuessDistribution[guessCount - 1]++;
                    }
                }
                WriteStats(stats,  _filepath);
            }
            finally { 
                fileMutex.ReleaseMutex();
            }
        }
    }
    public class Stats
    {
        public int totalPlayer { get; set; }//total num player in a day
        public int totalWinners { get; set; }//total winners
        public int[] GuessDistribution { get; set; } = new int[6];// max of guesses
        public string Date { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");//date to reset
        
    }

    
}
