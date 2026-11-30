using AliveErp.Spaces.Deliberation;

// Synthetic profiles, not a claim about human behavior or comparative voting-system quality.
public static class MechanismStudy
{
    public static void Run(Action<bool,string> check)
    {
        var first = Example.FirstRound().Rounds[0];
        var opts=first.Alternatives;
        int[] levels=[0,3,5];
        foreach(var n in new[]{3,5,9})
        {
            int cases=n==3?19683:1000;
            long[] resolved=new long[4], strategicGains=new long[4], comparable=new long[4];
            int disagreements=0;
            var rng=new Random(302026+n);
            for(var profile=0;profile<cases;profile++)
            {
                var digits=profile;
                var ballots=new Ballot[n];
                for(var i=0;i<n;i++)
                {
                    var scores=new Score[3];
                    for(var k=0;k<3;k++)
                    {
                        var digit=n==3?digits%3:rng.Next(3);
                        digits/=3;
                        scores[k]=new(opts[k].Id,levels[digit]);
                    }
                    ballots[i]=new("p"+i,false,scores,"");
                }
                var round=new Round(opts,ballots,[],"");
                var report=Protocol.EvaluateRound(round,n);
                string[] results=[report.ScoreLeader,report.StarLikeWinner,report.IrvLikeWinner,report.Result];
                for(var m=0;m<4;m++)if(results[m]!="")resolved[m]++;
                if(results.Where(x=>x!="").Distinct().Count()>1)disagreements++;
                // Fixed unilateral bullet strategy for a uniquely best option of person 0.
                var favorite=ballots[0].Scores.OrderByDescending(x=>x.Value).ToArray();
                if(favorite[0].Value==favorite[1].Value)continue;
                var modified=ballots.ToArray();
                modified[0]=ballots[0] with { Scores=opts.Select(x=>new Score(x.Id,x.Id==favorite[0].AlternativeId?5:0)).ToArray() };
                var after=Protocol.EvaluateRound(round with { Ballots=modified },n);
                string[] changed=[after.ScoreLeader,after.StarLikeWinner,after.IrvLikeWinner,after.Result];
                int Utility(string id)=>ballots[0].Scores.Single(s=>s.AlternativeId==id).Value;
                for(var m=0;m<4;m++)
                    if(results[m]!="" && changed[m]!="")
                    {comparable[m]++;if(Utility(changed[m])>Utility(results[m]))strategicGains[m]++;}
            }
            Console.WriteLine($"STUDY people={n} cases={cases} methods=score,star-like,irv-like,protocol-0.1 resolved=[{string.Join(",",resolved)}] disagreements={disagreements} strategicComparable=[{string.Join(",",comparable)}] strategicGains=[{string.Join(",",strategicGains)}]");
            check(resolved.All(x=>x>=0 && x<=cases) && strategicGains.Zip(comparable).All(x=>x.First<=x.Second),
                $"Synthetic profile study completed for {n} equally weighted participants");
        }
    }
}
