using System.Collections.Generic;

namespace Mamalyga.Core
{
    /// <summary>Субтитры комментатора — главный голос игры, как в ролике. Одна фраза не повторяется, пока не прозвучали остальные.</summary>
    public sealed class Captions
    {
        static readonly Dictionary<string, (string[] ru, string[] en)> Lines = new Dictionary<string, (string[], string[])>();
        static void L(string key, string ru, string en) => Lines.Add(key, (ru.Split('|'), en.Split('|')));
        static Captions()
        {
            L("start", "куда ты бежишь?|так, побежал|а куда мы?|опять он бежит|ну всё, погнали|сейчас пять минут и всё|завтрак был?|шнурки завязал?", "where are you running?|okay, he's off|wait, where are we going?|he's running again|alright, let's go|five minutes and we're done|did you have breakfast?|shoelaces tied?");
            L("two_good", "два хороших!|оба хорошие!|дайте два!|я не могу выбрать|а посередине нельзя?", "two good ones!|both are good!|gimme both!|I can't choose|can I take the middle?");
            L("two_bad", "оба так себе|а можно домой?|выбор без выбора|выборы, выборы…", "both kinda bad|can I go home?|a choice with no choice|pick your poison");
            L("good_bad", "ну тут понятно|только не туда|смотри куда бежишь|не перепутай", "well, obviously|just not that one|watch where you're going|don't mix them up");
            L("mystery", "а что внутри?|интересно…|не нажимай. нажми|это ловушка", "what's inside?|interesting...|don't press it. press it|it's a trap");
            L("miss", "а это оно|ну и ладно|потом вернёмся. нет", "there it goes|oh well|we'll come back later. no");
            L("exit_pvz", "о! ПВЗ!|у меня же смена|там посылка, кажется", "oh! the pickup point!|wait, I have a shift|there's a parcel, I think");
            L("exit_bus", "о! остановка!|это мой автобус?", "oh! a bus stop!|is that my bus?");
            L("exit_kvass", "о! квас!|пить хочу", "oh! kvass!|I'm thirsty");
            L("exit_baba", "о! бабушка!|пахнет мамалыгой", "oh! grandma!|I smell mamalyga");
            L("exit_fish", "о! лужа!|там рыба. точно рыба", "oh! a puddle!|there's fish in there. trust me");
            L("exit_beer", "о! пацаны!|это же гаражи!", "oh! the lads!|hey, the garages!");
            L("leap", "ооой|оооо-па|аааааа!|не прыгай!", "oooh|whooo-ops|aaaaah!|don't jump!");
            L("leap2", "и решил спрыгнуть|нормально же бежал|и ушёл гулять|дорога ему не нравится", "and he just jumped off|he was doing fine|and he went for a walk|he doesn't like roads");
            L("fall", "а мост был левее|наступил на ничего|гравитация. запомни", "the bridge was over there|stepped on nothing|gravity. remember this one");
            L("why", "зачем?|ну зачем?|куда?!", "why?|but why?|where to?!");
            L("roam", "тут хорошо. тихо|можно просто погулять|никто никуда не бежит|о, травка", "it's nice here. quiet|we can just walk around|nobody's in a hurry|oh, grass");
            L("roam_back", "батут вернёт наверх|там сверху что-то было…|ну что, назад?", "the trampoline goes back up|there was something up there...|so, back up?");
            L("tramp", "и обратно!|лифт сломан, есть батут|полетел на работу", "and back up!|elevator's broken, use this|flying to work");
            L("stop", "встал. стоит|перекур?|думает|всё, приехали|сеть пропала?", "he stopped. just standing|taking a break?|he's thinking|that's it, end of the line|lost signal?");
            L("stop_long", "ты тут?|я пока чай налью|голуби уже гнездо вьют|он уснул или я?", "you there?|I'll go make some tea|pigeons are nesting on him|is he asleep or am I?");
            L("reverse", "а, передумал|утюг пошёл проверять|назад в прошлое", "oh, changed his mind|going to check the iron|back to the past");
            L("jump", "оп!|прыг|физкультура", "hop!|boing|PE class");
            L("over", "перепрыгнул человека|он даже не заметил|через голову. вежливо", "jumped over a person|he didn't even notice|right over him. polite");
            L("edge", "не свались…|стой-стой-стой|ну прыгай уже", "don't fall...|wait-wait-wait|just jump already");
            L("pvz_in", "я пошёл в ПВЗ|смена началась|сейчас быстренько поработаю", "I went to the pickup point|shift started|just a quick bit of work");
            L("scan_ok", "пик!|ПИК!|пикнуло!", "beep!|BEEP!|it beeped!"); L("scan_best", "ИДЕАЛЬНЫЙ ПИК!|вот это пик!", "PERFECT BEEP!|what a beep!");
            L("scan_bad", "это не код, это палец|мимо|пик? не пик", "that's a finger, not a code|missed|beep? no beep");
            L("box_bad", "это не моё|что ты делаешь?!|там чужие носки", "that's not mine|what are you doing?!|those are someone's socks");
            L("box_ok", "держи|с вас спасибо|следующий!", "here you go|that'll be one thank-you|next!");
            L("shift_end", "смена всё. пацаны ждут|отработал. теперь можно|пивко с пацанами?", "shift's over. the lads are waiting|work done. now we can|beer with the lads?");
            L("back", "ладно, побежали дальше|на чём мы остановились?|а, точно, бежать", "okay, let's keep running|where were we?|oh right, running");
            L("win_hit", "выдано!|следующий!|не в мою смену|полетел|возврат оформлен", "delivered!|next!|not on my shift|there he goes|return processed");
            L("hurt", "ай|больно вообще-то|а я думал, смогу|меня клиент уронил", "ow|that actually hurt|I thought I could take him|dropped by a customer");
            L("dead", "ну всё|лицом в пол|отдохну тут|я так и хотел", "that's it|face to floor|I'll rest here|I meant to do that");
            L("spinner", "кто это тут поставил?|вжух|по лицу. классика", "who put this here?|whoosh|right in the face. classic");
            L("pendulum", "по жизни так|это был тапок?|маятник судьбы", "story of my life|was that a slipper?|the pendulum of fate");
            L("cross", "извините!|тут пешеходный?|корова главная|куда прёшь", "sorry!|is this a crosswalk?|the cow goes first|watch it");
            L("puddle", "мокро|поплыл|это квас?", "wet|and he's sliding|is this kvass?");
            L("wall", "посылки! хрупкое!|доставлено|это было важное", "parcels! fragile!|delivered|that was important");
            L("ball", "пинай!|го-о-ол!|мяч сам виноват", "kick it!|goooal!|it's the ball's fault");
            L("phone", "опять в телефоне|кто пишет? никто|смотри под ноги!|пять минуточек|в телефоне интереснее", "on the phone again|who's texting? nobody|watch your step!|just five minutes|the phone is more fun");
            L("track", "о, это моя!|сделай погромче|под это и бежать легче|кто это поёт?|ну наконец-то", "oh, my jam!|turn it up|easier to run to this|who sings this?|finally");
            L("phone_bump", "я же говорил: телефон|смотрел не туда|лайк поставил хоть?", "told you: the phone|looking the wrong way|did you at least like the post?");
            L("scooter", "самокат!|права есть?|дзынь-дзынь", "a scooter!|got a licence?|ding-ding");
            L("boulder", "сзади мамалыга!|НЕ ОСТАНАВЛИВАЙСЯ|бабушка наготовила", "mamalyga behind you!|DON'T STOP|grandma cooked a lot"); L("flat", "раскатало|теперь ты коврик", "rolled flat|you're a rug now");
            L("quiz_ok", "правильно! наверное|приз в студию!|а я бы так не ответил", "correct! probably|we have a winner!|I'd have said something else");
            L("dance", "ВНЕЗАПНЫЕ ТАНЦЫ!|о, моя песня!|ноги, что вы делаете?!", "SUDDEN DANCE!|oh, that's my song!|legs, what are you doing?!");
            L("dance_end", "так, о чём это мы|этого никто не видел|дышим…", "so, where were we|nobody saw that|breathe...");
            L("hang", "держись!|тапай! тапай!|мама, смотри, я турник", "hold on!|tap! tap!|mom, look, no hands. wait");
            L("hang_done", "есть! плюс к спине|а говорил, не умею|подтянулся", "yes! good for the back|and he said he couldn't|one whole pull-up");
            L("pigeon", "это что, голубь?|голубь украл батон|не отвлекайся. хотя смотри", "is that a pigeon?|that pigeon stole a baguette|don't get distracted. but look");
            L("flock", "у них собрание|воздушный парад|не смотри вверх с открытым ртом", "they have a meeting|it's an air show|don't look up with your mouth open");
            L("bigpigeon", "ЭТО ГОЛУБЬ?!|он ел мамалыгу", "IS THAT A PIGEON?!|he's been eating mamalyga");
            L("ufo", "корову забрали|верните корову!|опять они", "they took the cow|give the cow back!|them again");
            L("giant", "это Валера. он добрый|не наступи!|соседи сверху вышли", "that's Valera. he's nice|don't step on us!|the upstairs neighbour is out");
            L("rain", "дождь из мамалыги|открой рот|синоптики врали", "it's raining mamalyga|open your mouth|the forecast lied");
            L("house", "дом подпрыгнул. бывает|ты это видел?", "the house just hopped. it happens|did you see that?");
            L("chase", "ГДЕ МОЙ ЗАКАЗ?!|молодой человек!|вы ещё работаете?", "WHERE'S MY ORDER?!|excuse me!|are you still open?");
            L("mission_ok", "красавчик|есть!|а ты хорош", "nice one|yes!|you're good"); L("mission_fail", "ой, всё|забыли. проехали|а что было надо?", "oh, whatever|forget it. moving on|what was the task?");
            L("crew", "пацаны с тобой!|мы за тебя!|толпой веселее", "the lads are with you!|we got your back!|merrier in a crowd"); L("crew_hit", "это тебе за Серёгу!|разберёмся!|Толян пошёл", "this is for Serge!|we'll handle it!|Tolyan's going in");
            L("cannon", "это точно безопасно?|полезай|я не застрахован", "is this really safe?|get in|I'm not insured"); L("kick", "а это чья нога?|встань ровнее|волшебный пендель", "whose foot is that?|stand still|the magic kick");
            L("shot", "ПОЛЕТЕЕЕЛ!|пока-пока!|мамаааа", "HE'S FLYYYING!|bye-bye!|mommaaaa"); L("flip", "сальто!|ещё сальто!|меня тошнит", "backflip!|another flip!|I feel sick"); L("land", "сел. нормально сел|десять из десяти|встал, отряхнулся", "landed. decent landing|ten out of ten|got up, dusted off");
            L("shame", "не снимай|без лица, пожалуйста|закрой, я стесняюсь", "stop filming|no face, please|cover it, I'm shy");
            L("bus_wait", "просто жди|ничего не трогай|руки убрал", "just wait|don't touch anything|hands off"); L("bus_fail", "ну вот. уехал|просили же не трогать|пять секунд! ПЯТЬ!", "great. it left|we asked you not to touch|five seconds! FIVE!"); L("bus_ok", "ты смог. горжусь|вот это выдержка|автобус! маленький, но наш", "you did it. proud of you|what patience|a bus! small, but ours");
            L("kvass_ok", "ровно по черту!|ааах|как в детстве", "right on the line!|aaah|tastes like childhood"); L("kvass_bad", "пролил на штаны|недолив. жулики|ну кто так наливает", "all over my pants|short pour. crooks|who pours like that");
            L("beer_in", "о, живой! садись|мы думали, ты работаешь|мы тебя ждали. с утра", "look who's alive! sit down|thought you were working|been waiting. since morning"); L("beer_ok", "дзынь!|вот это чокнулись|хорошо пошла", "clink!|now that's a clink|that hit the spot"); L("beer_bad", "мимо кружки|всё на Толяна|куда ты целишься", "missed the mug|all over Tolyan|where are you aiming"); L("beer_end", "мы с тобой побежим!|всё, ты наш|фоткаемся!", "we're running with you!|you're one of us|photo time!");
            L("baba_in", "внучок! худой какой|руки мыл?|сейчас мамалыгу сварим", "sweetie! so skinny|washed your hands?|let's cook some mamalyga"); L("baba_stir", "мешай, не спи|чтоб без комочков|в одну сторону!", "keep stirring|no lumps, please|one direction only!"); L("baba_flip", "оп! и на доску|красавица какая", "hop! onto the board|what a beauty"); L("baba_cut", "ниткой режут, ниткой!|ровненько давай", "we cut it with thread!|nice and even now"); L("baba_ok", "вот это кусок!|как по линейке", "now that's a slice!|like with a ruler"); L("baba_bad", "ну и кто это съест? дед съест|кривенько, но вкусно", "who'll eat that one? grandpa will|crooked, but tasty"); L("baba_end", "кушай, кушай|возьми с собой|мало съел", "eat, eat|take some with you|you barely ate");
            L("fish_in", "тсс. рыба|главное — молчать|клёв тут бешеный", "shh. fish|the key is silence|they bite like crazy here"); L("fish_early", "рано! спугнул|тсс, я сказал", "too early! scared it|shh, I said"); L("fish_late", "ушла. вот такая была|проспал", "gone. it was THIS big|slept through it"); L("fish_ok", "ТЯНИ!|есть!|что-то тяжёлое", "PULL!|got it!|something heavy");
            L("debt", "кредит пришёл|здравствуйте, это банк", "your loan is here|hello, this is the bank"); L("fakewin", "ладно, шучу|рано радуешься|это была демоверсия", "kidding|not so fast|that was the demo version");
            L("poke", "не тыкай|щекотно|я вообще-то стою|ну чего|руки помой", "don't poke|that tickles|I'm just standing here|what|wash your hands"); L("dog", "у нас теперь собака|хороший мальчик", "we have a dog now|good boy"); L("toy", "му|зачем ты её толкаешь|она тебя запомнила", "moo|why are you pushing her|she'll remember you"); L("car", "сработала. теперь на весь двор|это не моя машина", "and now everyone's awake|that's not my car");
            L("idle", "о чём я думал?|а чайник выключил?|сколько время?|шаурма или домой?|я сейчас усну|а у голубей есть колени?|главное не забыть… забыл|почему я слышу цвета?|а вот если бы бегать назад?|кто вообще положил дорогу?|мне кажется, мы тут были|у меня ладони чешутся. к деньгам?", "what was I thinking about?|did I turn off the kettle?|what time is it?|shawarma or home?|I'm about to doze off|do pigeons have knees?|the main thing is to remember... forgot|why can I hear colours?|what if we ran backwards?|who put a road here?|I think we've been here|my palms itch. money?");
        }
        readonly Dictionary<string, List<int>> _left = new Dictionary<string, List<int>>(); readonly Rng _r; readonly HashSet<string> _first = new HashSet<string>(); // первая фраза — самая каноничная
        public Captions(Rng r) { _r = r; }
        public static IEnumerable<string> Keys => Lines.Keys;
        public static bool Has(string key) => Lines.ContainsKey(key);
        public static string[] LinesOf(string key) => Loc.En ? Lines[key].en : Lines[key].ru;

        public string Pick(string key)
        {
            if (!Lines.ContainsKey(key)) return key; var a = LinesOf(key); // незнакомый ключ — готовая фраза
            if (!_left.TryGetValue(key, out var l) || l.Count == 0) { l = new List<int>(); for (int i = 0; i < a.Length; i++) l.Add(i); _left[key] = l; if (_first.Add(key)) { l.Remove(0); return a[0]; } }
            int k = _r.Int(0, l.Count), id = l[k]; l.RemoveAt(k); return a[id];
        }
    }
}
