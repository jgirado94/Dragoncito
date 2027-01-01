// Saludos según la hora y preguntas con respuesta
using System;
using System.Collections.Generic;

namespace Dragoncito
{
    public class Question
    {
        public string Text; public string[] Answers, Replies; public int From, To;    // horas en que tiene sentido: [From, To), puede pasar la medianoche
        public Question(string t, int from, int to, params string[] ar)
        {
            Text = t; From = from; To = to; int n = ar.Length / 2; Answers = new string[n]; Replies = new string[n];
            for (int i = 0; i < n; i++) { Answers[i] = ar[2 * i]; Replies[i] = ar[2 * i + 1]; }
        }
        public bool Fits(int h) { return From < To ? h >= From && h < To : h >= From || h < To; }
    }

    public static class Chat
    {
        // 0 mañana (5-12), 1 tarde (12-19), 2 noche (19-5)
        public static int Period(int hour) { return hour >= 5 && hour < 12 ? 0 : hour >= 12 && hour < 19 ? 1 : 2; }
        public static string Greeting(int hour) { return new[] { "¡Buenos días!", "¡Buenas tardes!", "¡Buenas noches!" }[Period(hour)]; }

        public static readonly Question[] All = {
            new Question("¿Cómo vas?", 0, 24, "Muy bien", "¡Qué bueno! Así me gusta", "Más o menos", "Poco a poco. Aquí estoy contigo", "Mal", "Lo siento mucho. Tómate un respiro"),
            new Question("¿Cómo va tu día?", 9, 19, "Genial", "¡Me alegra un montón!", "Normal", "Un día tranquilo también vale", "Pesado", "Ánimo, ya queda menos"),
            new Question("¿Cómo amaneciste?", 5, 11, "Con energía", "¡A por el día entonces!", "Con sueño", "Yo también bostezo. Estírate un poco", "Regular", "Ojalá mejore el día. Te acompaño"),
            new Question("¿Qué tal estuvo tu día?", 19, 24, "Muy bien", "¡Qué alegría! Mañana, más", "Normal", "Ahora toca descansar", "Difícil", "Ya pasó. Mañana será otro día"),
            new Question("¿Ya tomaste agua?", 8, 23, "Sí", "¡Muy bien! Yo prefiero la lava", "Todavía no", "Pues ve por un vaso, yo vigilo el PC"),
            new Question("¿Ya almorzaste?", 12, 15, "Sí", "¡Qué rico! ¿Me guardaste algo?", "Todavía no", "¡Come algo! Con hambre no se vuela"),
            new Question("¿Has descansado la vista un rato?", 10, 23, "Sí", "¡Perfecto! Ojos de dragón", "Todavía no", "Mira algo lejano unos 20 segundos"),
            new Question("¿Todavía sin dormir?", 0, 5, "Ya casi", "Descansa pronto. Yo cuido el PC", "No tengo sueño", "Entonces te hago compañía"),
        };

        // Una pregunta adecuada a la hora, distinta de la anterior
        public static Question Pick(int hour, Question last, Random rnd)
        {
            List<Question> l = new List<Question>(); foreach (Question q in All) if (q.Fits(hour) && q != last) l.Add(q);
            return l[rnd.Next(l.Count)];
        }
    }
}
