using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SmartClipboard.Core
{
    // Conservative English editing. No remote service, prompt, or implicit replacement.
    internal static class Writing
    {
        internal const int Limit = 12000;
        private const RegexOptions Flags = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(300);
        private static readonly Dictionary<string, string> Words = Vocabulary();
        private static Dictionary<string, string> Vocabulary()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            void Add(string target, string variants)
            {
                foreach (var word in variants.Split(' '))
                    d[word] = target;
            }
            Add("the", "teh thhe hte thw");
            Add("this", "thsi tihs");
            Add("that", "taht thta");
            Add("these", "thees thses");
            Add("there", "tehre therre");
            Add("their", "thier");
            Add("what", "waht whta whaht");
            Add("with", "wiht wihth wtih");
            Add("which", "whihc whcih wich");
            Add("when", "wehn");
            Add("where", "wher wherre");
            Add("you", "yuo ypu yoi yuou youu yoou");
            Add("your", "yuor yoru yor");
            Add("please", "plz pls plse pleae pleese plese plss pleasse");
            Add("thanks", "thnks thx thanx thankss");
            Add("thank", "thnak thnk");
            Add("receive", "recieve recive receve");
            Add("received", "recieved recived receieved");
            Add("separate", "seperate seprate separete");
            Add("separately", "seperately");
            Add("tomorrow", "tommorow tommorrow tomorow");
            Add("today", "todya");
            Add("yesterday", "yesturday yestarday");
            Add("because", "becuase becouse becasue beacuse bcz becuz");
            Add("meeting", "metting meetign meetiing");
            Add("report", "reprot repot reportt");
            Add("file", "fiel fike fiele");
            Add("application", "applciation applicaton applicaiton apllication appliction");
            Add("message", "mesage messsage messgae messege msg");
            Add("send", "sned sedn");
            Add("project", "proejct projcet projetc prj prject");
            Add("work", "wrok wrk");
            Add("working", "workign wroking workinh workking");
            Add("system", "sytem systme sysytem");
            Add("install", "intall instal isntall");
            Add("version", "verison verstion veriosn verion");
            Add("download", "downlaod downalod donwload");
            Add("remove", "rmeove remvoe remve");
            Add("available", "avaliable availabel availble availabe");
            Add("professional", "profesional proffesional proffessional");
            Add("important", "importent imporant");
            Add("definitely", "definately definetly");
            Add("necessary", "neccessary necesary neccesary");
            Add("information", "infromation informtion");
            Add("grammar", "grammer grammmar gramar");
            Add("grammatical", "grammertical grammetical gramaticall gramatical");
            Add("word", "workd wrod");
            Add("accurate", "acurate accurrate accurat");
            Add("between", "betweem betwean");
            Add("opening", "opeaning openning");
            Add("finger", "gfinget finget");
            Add("currently", "curently currenty");
            Add("shortcut", "shorcut shortuct");
            Add("many", "mnay mannyy");
            Add("issues", "isues issus issuses isssues");
            Add("clipboard", "clipbaord clipboad clipbord clipoard");
            Add("multiple", "mulitple mutliple multipal");
            Add("text", "txet tetx");
            Add("copying", "copingg copyig copyingg");
            Add("animations", "animatons aniamtions");
            Add("animation", "aniamtion animaton animtaion");
            Add("something", "somthing somehting somehing somethign");
            Add("features", "feautres featuers featurs");
            Add("interrupts", "intreputs interupts intripts");
            Add("between", "betwen betweeen");
            Add("default", "defualt defalt");
            Add("correct", "corect corrrect");
            Add("cannot", "cannnot");
            Add("button", "buton bottonn");
            Add("excellent", "excelent excellant");
            Add("believe", "beleive");
            Add("successful", "succesful successfull sucessful");
            Add("successfully", "succesfully successfuly sucessfully");
            Add("environment", "enviroment envirnoment");
            Add("actually", "actualy acutally");
            Add("already", "allready alreay");
            Add("spelling", "speling spellling");
            Add("mistakes", "mistkaes misstakes");
            Add("error", "eror errror");
            Add("issue", "isue issuse");
            Add("problem", "porblem probelm problm");
            Add("again", "agian");
            Add("everything", "everyting everthing everythnig");
            Add("hello", "helo helllo heloo hlelo");
            Add("friend", "freind frnd");
            Add("address", "adress addres");
            Add("sorry", "sory sorrry");
            Add("understand", "understnad undestand");
            Add("want", "wnat");
            Add("really", "realy");
            Add("good", "goood gud");
            Add("about", "abotu abt");
            Add("people", "poeple peopel");
            Add("time", "tiem");
            Add("some", "soem");
            Add("need", "nead needd");
            Add("help", "hlep hepl");
            Add("let", "ltet");
            Add("also", "alos aslo");
            Add("only", "onyl");
            Add("meeting", "meetng");
            Add("before", "befor beofre");
            Add("done", "doen");
            Add("right", "rigth rihgt");
            Add("can", "cna caan");
            Add("could", "coud cld cud");
            Add("would", "woud wld");
            Add("should", "shoud shld");
            Add("have", "hvae ahve hav");
            Add("has", "hsa");
            Add("are", "aer");
            Add("and", "adn");
            Add("don't", "dont");
            Add("doesn't", "doesnt");
            Add("didn't", "didnt");
            Add("isn't", "isnt");
            Add("aren't", "arent");
            Add("wasn't", "wasnt");
            Add("weren't", "werent");
            Add("won't", "wont");
            Add("can't", "cant");
            Add("couldn't", "couldnt");
            Add("wouldn't", "wouldnt");
            Add("shouldn't", "shouldnt");
            Add("haven't", "havent");
            Add("hasn't", "hasnt");
            Add("hadn't", "hadnt");
            Add("I'm", "im");
            Add("I've", "ive");
            Add("you're", "youre");
            Add("they're", "theyre");
            Add("you'll", "youll");
            Add("that's", "thats");
            Add("what's", "whats");
            Add("there's", "theres");
            Add("seems", "seemes");
            Add("English", "english");
            Add("Linux", "linux");
            Add("GitHub", "github");
            Add("AWS", "aws");
            Add("PDF", "pdf");
            Add("Monday", "monday");
            Add("Tuesday", "tuesday");
            Add("Wednesday", "wednesday");
            Add("Thursday", "thursday");
            Add("Friday", "friday");
            Add("Saturday", "saturday");
            Add("Sunday", "sunday");
            return d;
        }
        private static string Lead(string from, string to) => from.Length > 0 && char.IsUpper(from[0]) && to.Length > 0 ?
            char.ToUpperInvariant(to[0]) + to.Substring(1) : to;
        private static readonly Regex Shield = new Regex(
            @"\x60[^\x60\r\n]*\x60|(?:https?://|www\.)[^\s<>]+|(?<![\w.+-])[\w.+-]+@[\w.-]+\.\w+|(?:[A-Z]:\\|/|\.\.?/)\S+|\b[\w-]+(?:[._/][\w-]+)+\b|(?<!\w)--?[\w-]+|\b\w*\d\w*\b",
            Flags, Timeout);
        private static readonly Regex CodeLine = new Regex(@"^\s*(?:[$#>]|(?:sudo|git|cd|python3?|docker|kubectl|npm|aws|systemctl|def|import|export|function|const|var)\s+)|[{}]|=>|&&|::|==|</?\w+>|\b[a-z_]\w*\(.*\)\s*;?\s*$", Flags, Timeout);
        private static readonly Regex Ask = new Regex(@"^(?:(?:hi|hey|hello)[, ]+)?(?:(?:can|could|will|would|do|did|have|are|may|should|shall|must)\s+(?:you|we|i|they|he|she|it)\b|(?:what|why|how|where|when|who)\s+(?:is|am|are|do|did|does|would|can|will|has|have|should|was|were|doesn't|don't|isn't|aren't)\b|(?:is|was|does|has)\s+(?:it|he|she|this|that|there|the)\b)", Flags, Timeout);

        private static string Process(string text, Func<string, string> edit)
        {
            if (text.Length > Limit || text.IndexOf('\uE000') >= 0)
                return text;
            var parts = Regex.Split(text, @"(\r\n|[\r\n])");
            bool fenced = false;
            for (int i = 0; i < parts.Length; i += 2)
            {
                string line = parts[i];
                if (line.TrimStart().StartsWith(new string((char)96, 3), StringComparison.Ordinal))
                { fenced = !fenced; continue; }
                if (fenced || line.Length == 0 || line.Contains("\t") || CodeLine.IsMatch(line) || !Regex.IsMatch(line, "[A-Za-z]"))
                    continue;
                int left = line.Length - line.TrimStart().Length;
                var protectedText = new List<string>();
                string body = Shield.Replace(line.Trim(), m =>
                {
                    protectedText.Add(m.Value);
                    return "\uE000" + (protectedText.Count - 1) + "\uE001";
                });
                if (!Regex.IsMatch(body, "[a-zA-Z]"))
                    continue;
                string result = edit(body);
                result = Regex.Replace(result, @"\uE000(\d+)\uE001", m => protectedText[int.Parse(m.Groups[1].Value)]);
                parts[i] = line.Substring(0, left) + result;
            }
            return string.Concat(parts);
        }
        private sealed class Edit
        {
            private readonly Regex re;
            private readonly string replacement;
            internal Edit(string pattern, string replacement)
            { re = new Regex(pattern, Flags, Timeout); this.replacement = replacement; }
            internal string Apply(string text) => re.Replace(text, m => Lead(m.Value, m.Result(replacement)));
        }
        private static readonly Edit[] Grammar ={
            new(@"\bu\b","you"),new(@"\bur\b(?= \w)","your"),new(@"\bi\b","I"),
            new(@"\bmanny (?=issue|problem|feature|thing|file|time|mistake|error|message|word|case|way|change|option|day|server|command|button)","many "),
            new(@" +"," "),new(@"\b(the|a|an|to|and|is|are|it|of|my|your|I|please|for|in) +\1\b","$1"),
            // Competing determiners. Preserve "the" for a specific noun and
            // let the existing a/an rules handle indefinite noun phrases.
            new(@"\b(?:an? the|the (?-i:an?)) (?=[a-z])","the "),
            new(@"\b(?:an? ){2,}(?=[a-z])","a "),
            new(@"\b(?:the|an?) (my|your|his|our|their|its) (?=[a-z])","$1 "),
            new(@"\b(my|your|his|our|their|its) (?:an?|the) (?=[a-z])","$1 "),
            new(@"\bthis is an? (?=(?:files|documents|mistakes|questions|problems|changes|errors|issues|pictures|apples|messages|options)\b(?:[.!?,]|$))","these are "),
            new(@"\bthat is an? (?=(?:files|documents|mistakes|questions|problems|changes|errors|issues|pictures|apples|messages|options)\b(?:[.!?,]|$))","those are "),
            new(@"\b(?:a|an) (files|documents|mistakes|questions|problems|changes|errors|issues|pictures|apples|messages|options)\b(?=[.!?,]|$)","$1"),
            new(@"\b(one of (?:the|my|our|their|your)) (file|option|feature|problem|issue|friend|project|question|message|error|document|button)\b(?= (?:is|was|has|does|did|will|can)|[.!?,]|$)","$1 $2s"),
            new(@"\bthis (files|documents|mistakes|questions|errors|issues|messages|options)\b(?= (?:are|were|have)\b)","these $1"),
            new(@"\bthat (files|documents|mistakes|questions|errors|issues|messages|options)\b(?= (?:are|were|have)\b)","those $1"),
            new(@"^(the|my|your|this|that|our) (file|document|project|server|service|app|command|button|shortcut|feature) are\b","$1 $2 is"),
            new(@"\b(he|she|it|this|that|everyone|someone|nobody) (are|am)\b","$1 is"),
            new(@"\b(we|you|they|these|those|people) (is|am)\b","$1 are"),
            new(@"\bI (?:are|is)\b","I am"),new(@"\b(I|we|you|they|these|those|people) has\b","$1 have"),
            new(@"(?<!do )(?<!does )(?<!did )(?<!can )(?<!will )(?<!would )(?<!should )\b(he|she|it|this|that|everyone|someone) have\b","$1 has"),
            new(@"\b(we|you|they|people) was\b","$1 were"),
            new(@"\b(he|she|it|this|that) don['’]t\b","$1 doesn't"),new(@"\b(I|we|you|they) doesn['’]t\b","$1 don't"),
            new(@"^(he|she|it|this|that|everyone|someone) do not\b","$1 does not"),
            new(@"\b(I|we|you|they) does not\b","$1 do not"),
            new(@"\b(the|my|your|our|this) (app|file|server|button|project|shortcut|clipboard|feature|command|service) (?:don't|do not)\b","$1 $2 doesn't"),
            new(@"^(the|my|your|our|these|those) (files|servers|buttons|commands|features|shortcuts|apps|issues|problems) (?:is|am)\b","$1 $2 are"),
            new(@"\b(many|several|multiple|these|those|two|three|few) (issue|file|feature|time|mistake|thing|error|server|command|project|problem|option|day|message|application|version|image|change|button|line|word|example|question|reason)\b(?! (?:type|name|path|code|log|format|number|report|message|size|extension|system|limit|manager|request)s?\b)","$1 $2s"),
            new(@"\bthere is (many|several|multiple|too many|a few|two|three)\b","there are $1"),
            new(@"\bthere are (a|an|one) (problem|issue|error|mistake|file|server|question|reason)\b","there is $1 $2"),
            new(@"^(why|how|where|when) (he|she|it|this|that|they|you|we|I) (is|are|am|was|were)\b","$1 $3 $2"),
            new(@"^why ((?:my|your|the|this) (?:app|file|code|button|project|shortcut|clipboard|feature|command|server|service)) (is|was)\b","why $2 $1"),
            new(@"^why ((?:my|your|the|these) (?:apps|files|features|shortcuts|commands|servers|services)) (are|were)\b","why $2 $1"),
            new(@"^(why|how|when|where) (he|she|it) (?:don't|doesn't)\b","$1 doesn't $2"),
            new(@"^(why|how|when|where) (you|they|we|I) don't\b","$1 don't $2"),
            new(@"\b(he|she|it) is agree\b","$1 agrees"),
            new(@"\b(we|you|they) are agree\b","$1 agree"),
            new(@"\bI am not (understand|know|want|need|think|agree|remember)\b","I do not $1"),
            new(@"\b(he|she|it) is not (understand|know|want|need|think|agree|remember)\b","$1 does not $2"),
            new(@"\b(we|they|you) are not (understand|know|want|need|think|agree|remember)\b","$1 do not $2"),
            new(@"^(I|he|she|we|they|you) (?:(?:am|is|are) )?go(?:es)? to (?=[\w ]{1,55} yesterday\b)","$1 went to "),
            new(@"\b(I am|he is|she is|we are|they are|you are) go to\b","$1 going to"),
            new(@"(?:^|(?<=[.!?] ))(he|she|it) (play|need|want|like|work|look|know|seem|start|show|think|make|come|help|take|say|use|feel|give|run|eat|drink|read|write|live|speak|love|send|open|check|support|fail|stop|appear|require|keep|call|understand|prefer|mean)\b","$1 $2s"),
            new(@"(?:^|(?<=[.!?] ))(he|she|it) (go|do|watch|fix|teach)\b","$1 $2es"),
            new(@"(?:^|(?<=[.!?] ))(he|she|it) (stud|tr|cop|carr)y\b","$1 $2ies"),
            new(@"\b(I|we|you|they) (go|do|watch|fix|teach)es\b","$1 $2"),
            new(@"\b(I|we|you|they) (play|need|want|like|work|look|know|eat|live|read|speak|love|think|use|make)s\b","$1 $2"),
            new(@"\b(does|did|do|doesn't|didn't|don't|can|could|will|would|should|must) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})(go|do|watch|fix|teach)es\b","$1 $2$3"),
            new(@"\b(does|did|do|doesn't|didn't|don't|can|could|will|would|should|must) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})(like|want|need|play|work|look|know|come|use|eat|live|read|support|make|give|help|love|run|think|show|send|understand|have)s\b","$1 $2$3"),
            new(@"\b(does|did|doesn't|didn't|can|will|should) ((?:(?:he|she|it|you|we|they|I|not) ){0,2})has\b","$1 $2have"),
            new(@"\b(did|didn't|doesn't|don't|can|cannot|will|would|should|must) (get|take|say)s\b","$1 $2"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})went\b","$1 $2go"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})knew\b","$1 $2know"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})sent\b","$1 $2send"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})(work|call|finish|install|complete|start|allow|ask|check|play|open|want|need|help|look|fix)ed\b","$1 $2$3"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})(receive|like|use|arrive|change)d\b","$1 $2$3"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})made\b","$1 $2make"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})understood\b","$1 $2understand"),
            new(@"\b(did|didn't) ((?:(?:he|she|it|they|you|we|I|not) ){0,2})wrote\b","$1 $2write"),
            new(@"\b(have|has|had) took\b","$1 taken"),
            new(@"\b(have|has|had) ate\b","$1 eaten"),
            new(@"\b(have|has|had) came\b","$1 come"),
            new(@"\b(have|has|had) gave\b","$1 given"),
            new(@"\b(have|has|had) spoke\b","$1 spoken"),
            new(@"\b(have|has|had) forgot\b","$1 forgotten"),
            new(@"\b(to|can|cannot|can't|could|please|should|will) login\b","$1 log in"),
            new(@"\bto log in into\b","to log into"),
            new(@"\b(will|should|could|would|must|to) able to\b","$1 be able to"),
            new(@"\b(school|office|work|gym|home|college|class|cricket|football|here|there|it|this) everyday(?=[,.?!]|$)","$1 every day"),
            new(@"\b(go|going|goes|went) to (office|gym|market)\b(?= (?:today|yesterday|tomorrow|now|every|on|by|for)\b|[,.?!]|$)","$1 to the $2"),
            new(@"\b(did|didn't|doesn't|can|will) (went|goes)\b","$1 go"),
            new(@"\b(doesn't|can|will) sent\b","$1 send"),
            new(@"\b(did|didn't) got\b","$1 get"),new(@"\b(did|didn't) had\b","$1 have"),
            new(@"\b(did|didn't) came\b","$1 come"),new(@"\b(did|didn't) saw\b","$1 see"),
            new(@"\b(have|has|had) went\b","$1 gone"),new(@"\b(have|has|had) send\b","$1 sent"),
            new(@"\b(have|has|had) wrote\b","$1 written"),new(@"\b(have|has|had) did\b","$1 done"),
            new(@"\b(have|has|had) saw\b","$1 seen"),new(@"\bI am agree\b","I agree"),
            new(@"^I (?:am )?having (problem|question|meeting|issue|error)\b","I am having a $1"),
            new(@"^(the|this|my|your) (file|app|server|service|button|command|clipboard|feature|shortcut) not working\b","$1 $2 is not working"),
            new(@"\b(should|could|would) of (been|done|seen|had|sent|gone)\b","$1 have $2"),
            new(@"\ba (?=(?!uni(?:t|v|que|on)|use|user|useful|one\b|once\b|euro|url\b|usb\b)[aeiou][a-z]+\b|hour\b|honest\b)","an "),
            new(@"\ban (?=(?!hour\b|honest\b|honour\b|honor\b|(?-i:[A-Z]{2,}\b))[b-df-hj-np-tv-z][a-z]+\b|user\b|unit\b|university\b)","a "),
            new(@"\byour (welcome|going|doing|looking|late)\b","you're $1"),
            new(@"\b(let me know|tell me) weather\b","$1 whether"),new(@"\b(discuss(?:ed|ing)?) about\b","$1"),
            new(@"\b(return|reply) back\b","$1"),
            new(@"\blooking forward to (hear|meet|see|work|talk)\b","looking forward to $1ing"),
            new(@"(?<!is )(?<!was )(?<!isn't )\b(he|she|it) not (working|coming|going|able|sure|available|ready)\b","$1 is not $2"),
            new(@"(?<!am )(?<!was )\bI not (working|coming|going|able|sure|available|ready)\b","I am not $1"),
            new(@"(?<!are )(?<!were )\b(you|they|we) not (working|coming|going|able|sure|available|ready)\b","$1 are not $2"),
            new(@"^(hi|hey|hello) (?=(?:can|could|will|would|please|I|we|you|how|the|do)\b)","$1, "),
            new(@" +([,.?!])","$1"),new(@"([,;!?])(?=[A-Za-z])","$1 ")
        };
        private static readonly Edit[] Casual ={
            new(@"^(?:dear|hello|greetings)\b","hey"),
            new(@"\b(?:would you be able to|could you please|could you kindly|would you please|could you|would you)\b","can you"),
            new(@"\bI would like to know if\b","I was wondering if"),new(@"\bI would like to\b","I'd like to"),
            new(@"\bI am writing to (?:inquire|enquire) (?:about|regarding)\b","I wanted to ask about"),
            new(@"\bI am writing to (?:inform|notify) you that\b","just a quick note that"),
            new(@"\b(?:I would appreciate it if you could|I kindly request that you)\b","can you"),
            new(@"\b(?:please )?do not hesitate to (?:contact me|reach out)\b","feel free to reach out"),
            new(@"\bat your earliest convenience\b","when you get a chance"),new(@"\bas soon as possible\b","as soon as you can"),
            new(@"\b(?:please|kindly) let me know\b","let me know"),new(@"\bprovide me with\b","give me"),
            new(@"\bregarding\b","about"),new(@"\bassist\b","help"),new(@"\bassistance\b","help"),
            new(@"\bthank you(?: very much)?\b","thanks"),new(@"\bI apologize for\b","sorry about"),
            new(@"\bI am sorry\b","sorry"),new(@"\bI am\b","I'm"),
            new(@"\b(I|we|you|they) have (been|sent|done|finished|completed|shared|made)\b","$1've $2"),
            new(@"\bwill not\b","won't"),new(@"\b(I|we|you|they|he|she|it) will\b","$1'll"),
            new(@"\b(you|they|we) are\b","$1're"),new(@"\b(it|that) is\b","$1's"),
            new(@"\bcannot\b","can't"),new(@"\b(do|is|does|did|was|are|would|could|should) not\b","$1n't"),
            new(@"\b(?:at present|currently)\b","right now"),new(@"\bdue to the fact that\b","because"),
            new(@"\bin order to\b","to"),new(@"\brequire\b","need"),new(@"\brequires\b","needs"),
            new(@"^best regards\b","thanks"),new(@"^(?:please|kindly) (send|share|check|review|confirm|tell)\b","can you $1")
        };
        private static readonly Edit[] Professional ={
            new(@"^(?:hey|hi|yo)\b","hello"),
            new(@"\b(?:can|could|would|will) you (?:please |kindly )?(?=(?:send|share|check|look|provide|tell|let|give|review|help|update|confirm|forward|join|finish|upload|explain|fix|do|make|call|reply|take|meet|show|get|try|create|change|schedule|find|move|open|add|remove|complete|approve|write|read|bring|pass|resend|arrange|submit|respond)\b)","could you please "),
            new(@"^(?:please |kindly )?(send|share|check|review|confirm|forward|update|give|tell|show|explain|fix|provide|call|help|submit|arrange)\b","could you please $1"),
            new(@"\bgive me an update\b","provide an update"),new(@"\bgive me (the|a|an)\b","send me $1"),
            new(@"\btell me (if|when|whether|once)\b","let me know $1"),new(@"^let me know if you need\b","please let me know if you need"),
            new(@"\basap\b","as soon as possible"),new(@"\bwhen you (?:get a chance|have time)\b","at your convenience"),
            new(@"\b(?:just )?wanna\b","would like to"),new(@"\bgonna\b","going to"),
            new(@"\bgotta\b","need to"),new(@"\bI (?:just )?want to\b","I would like to"),
            new(@"\bI (?:just )?wanted to ask about\b","I am writing to ask about"),
            new(@"\bI need your help\b","I would appreciate your help"),
            new(@"\bthanks(?: a lot| so much)?\b","thank you"),new(@"\b(?:I(?:'m| am) )?sorry (?:about|for)\b","I apologize for"),
            new(@"\blet's\b","let us"),new(@"\bI['’]m\b","I am"),new(@"\b(we|they|you)['’]re\b","$1 are"),
            new(@"\b(I|we|they|you)['’]ve\b","$1 have"),new(@"\b(I|we|they|you|it|he|she)['’]ll\b","$1 will"),
            new(@"\b(it|that|there)['’]s\b","$1 is"),new(@"\bcan['’]t\b","cannot"),new(@"\bwon['’]t\b","will not"),
            new(@"\b(do|is|does|did|was|are|were|has|have|would|could|should)n['’]t\b","$1 not"),
            new(@"\bget back to me\b","respond to me"),new(@"\bget back to you\b","follow up with you"),
            new(@"\bI am not able to\b","I am unable to"),new(@"\bcan we\b","could we"),
            new(@"\bright now\b","at the moment"),new(@"\bby eod\b","by the end of the day"),
            new(@"\bFYI\b","for your information"),new(@"\bI think we should\b","I suggest we")
        };
        private static string Finish(string s)
        {
            s = Regex.Replace(s, @"(?:^|[.!?] +)[a-z]", m => m.Value.ToUpperInvariant());
            string last = Regex.Split(s, @"[.!?] +").Last();
            if (Ask.IsMatch(last) && s.EndsWith(".", StringComparison.Ordinal))
                return s.Substring(0, s.Length - 1) + "?";
            if (s.Length > 0 && char.IsLetter(s[s.Length - 1]) && Regex.IsMatch(s, @"[A-Za-z] [A-Za-z]"))
                return s + (Ask.IsMatch(last) ? "?" : ".");
            return s;
        }
        internal static string Correct(string input, Func<string, string> spell = null)
        {
            return Process(input, s =>
            {
                s = Regex.Replace(s, @"\b[A-Za-z]+\b", m =>
                {
                    string w = m.Value;
                    if (w.Length > 1 && w.All(char.IsUpper))
                        return w;
                    return Words.TryGetValue(w, out string term) ? Lead(w, term) : w;
                });
                foreach (var edit in Grammar)
                    s = edit.Apply(s);
                if (spell != null)
                {
                    try { s = spell(s) ?? s; }
                    catch (Exception) { /* Local edits remain usable without Windows spelling. */ }
                }
                return Finish(s);
            });
        }
        internal static string Rewrite(string clean, bool casual)
        {
            return Process(clean, s =>
            {
                foreach (var edit in casual ? Casual : Professional)
                    s = edit.Apply(s);
                return Finish(s);
            });
        }
    }
}
