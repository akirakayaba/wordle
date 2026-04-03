using Grpc.Core;
using WordServer.Protos;
using System.Text.Json;
using System.IO;
using Microsoft.AspNetCore.Routing.Constraints;
namespace WordServer.Services
{
    public class DailyWordService : GetWord.GetWordBase
    {
        private readonly List<string>? _words;
        private const string fname = "wordle.json";
        string todayWord = "";
        /*constructor for the class that on call deseerialize from a JSON file
          and stores it in a list*/
        public DailyWordService()
        {
            string json = File.ReadAllText(fname);
           _words = JsonSerializer.Deserialize<List<string>>(json);
        }
        /*creates an index with date as a number ex: 1 in 365 gives the first word in the list
          gives a new word invoked diffrent days and same word for same day*/
        public override Task<DailyWord> GetDailyWord(Empty request, ServerCallContext context)
        {
            int todaysIdx = DateTime.Today.DayOfYear;

            return Task.FromResult(new DailyWord { Word = _words![todaysIdx] });

        }

        /*takes a word to validate and returns true if the word matches the actuall word*/
        public override Task<IsValidWord> ValidateWord(WordToValidate request, ServerCallContext context)
        {
            string word = request.WordToVali;

            return Task.FromResult(new IsValidWord { Valid = _words!.Contains(word) });
        }

    }
}