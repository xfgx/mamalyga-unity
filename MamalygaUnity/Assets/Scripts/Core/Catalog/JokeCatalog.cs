using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    public enum JokeKind { OnTheGo, OnStop, Proximity, Interact }
    public enum JokePlace { Background, TrackSide }

    public sealed class JokeDef
    {
        public string Id, Title; public JokeKind Kind; public JokePlace Place;
        public JokeDef(string id, JokeKind k, JokePlace p, string title) { Id = id; Kind = k; Place = p; Title = title; }
    }

    /// <summary>Самостоятельные шутки трассы. Шутки веток (ПВЗ, киоск и т.п.) и продолжения живут в своих сценах.</summary>
    public static class JokeCatalog
    {
        static List<JokeDef> _all;
        public static IReadOnlyList<JokeDef> All { get { Ensure(); return _all; } }
        public static JokeDef Get(string id) { Ensure(); return _all.FirstOrDefault(j => j.Id == id); }

        static void Ensure()
        {
            if (_all != null) return;
            var G = JokeKind.OnTheGo; var S = JokeKind.OnStop; var P = JokeKind.Proximity; var I = JokeKind.Interact;
            var B = JokePlace.Background; var T = JokePlace.TrackSide;
            _all = new List<JokeDef>
            {
                new JokeDef("pigeon_bench", S, T, "Голубь кормит маленьких мужчин"),
                new JokeDef("duck_driver", I, T, "Маршрутчик управляет утками"),
                new JokeDef("shadow_painter", S, T, "Рабочий красит тень"),
                new JokeDef("cursor", G, B, "Огромный курсор"),
                new JokeDef("granny_chair", G, T, "Бабушка на офисном кресле"),
                new JokeDef("traffic_apples", P, T, "Светофор из яблок"),
                new JokeDef("route_leash", G, B, "Маршрутная линия на поводке"),
                new JokeDef("angry_door", P, T, "Злая дверь"),
                new JokeDef("mannequin", P, T, "Манекен-повторюшка"),
                new JokeDef("elevator", S, T, "Лифт с подъездом внутри"),
                new JokeDef("lone_leg", G, B, "Одинокая нога"),
                new JokeDef("circle_guard", P, T, "Охранник круга"),
                new JokeDef("fish_roof", G, B, "Рыба с удочкой на крыше"),
                new JokeDef("end_credit", G, T, "Бегущий титр «Конец»"),
                new JokeDef("phone_pigeon", S, T, "Голубь с телефоном"),
                new JokeDef("president_greet", G, B, "Президент здоровается с домофонами"),
                new JokeDef("fridge_running", G, B, "Работающий холодильник бежит"),
                new JokeDef("umbrella_cloud", G, B, "Персональная туча"),
                new JokeDef("parking_cat", I, T, "Кот на парковке"),
                new JokeDef("queue_wall", S, T, "Очередь в стену"),
                new JokeDef("billboard_self", G, B, "Билборд с героем"),
                new JokeDef("snowman_beach", G, B, "Снеговик загорает"),
                new JokeDef("walking_house", G, B, "Дом на ногах"),
                new JokeDef("karaoke_hydrant", I, T, "Гидрант поёт"),
                new JokeDef("bench_press", G, B, "Скамейка жмёт мужика"),
                new JokeDef("pothole_pool", P, T, "Яма с бортиком и вышкой"),
                new JokeDef("wifi_grandpa", S, T, "Дед раздаёт вайфай"),
                new JokeDef("sign_spinner", G, B, "Табличка «Не крутить» крутится"),
                new JokeDef("balcony_choir", G, B, "Хор балконов"),
                new JokeDef("road_sign_tired", P, T, "Уставший знак присел"),
                new JokeDef("cloud_rent", G, B, "Облако сдаётся")
            };
        }
    }
}
