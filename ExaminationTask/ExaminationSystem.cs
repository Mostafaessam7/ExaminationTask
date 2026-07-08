using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ExaminationSystem
{
    public enum QuestionLevel { Easy = 1, Medium = 2, Hard = 3 }
    public enum ExamMode { Queued, Starting, Finished }

    public class Answer
    {
        public int AnswerId { get; set; }
        public string Text { get; set; }
        public bool IsCorrect { get; set; }

        public Answer() : this(0, string.Empty, false) { }
        public Answer(int answerId, string text) : this(answerId, text, false) { }
        public Answer(int answerId, string text, bool isCorrect)
        {
            AnswerId = answerId;
            Text = text;
            IsCorrect = isCorrect;
        }

        public override string ToString() => $"{AnswerId}. {Text}";
    }

    public class AnswerList : List<Answer>
    {
        public AnswerList() : base() { }
        public AnswerList(IEnumerable<Answer> answers) : base(answers) { }

        public List<Answer> CorrectAnswers => this.Where(a => a.IsCorrect).ToList();

        public void Display()
        {
            foreach (var ans in this)
                Console.WriteLine($"   {ans}");
        }
    }

    public abstract class Question
    {
        public string Header { get; set; }
        public string Body { get; set; }
        public int Marks { get; set; }
        public QuestionLevel Level { get; set; }
        public AnswerList Answers { get; set; }
        public int AchievedMarks { get; protected set; }

        protected Question() : this(string.Empty, string.Empty, 0, QuestionLevel.Easy) { }
        protected Question(string header, string body, int marks) : this(header, body, marks, QuestionLevel.Easy) { }
        protected Question(string header, string body, int marks, QuestionLevel level)
        {
            Header = header;
            Body = body;
            Marks = marks;
            Level = level;
            Answers = new AnswerList();
        }

        public abstract void SetAnswers();
        public abstract void CheckAnswer(bool showCorrectAnswer);

        public void Display()
        {
            Console.WriteLine($"{Header} (Marks: {Marks})");
            if (!string.IsNullOrWhiteSpace(Body))
                Console.WriteLine(Body);

            int num = 1;
            foreach (var ans in Answers)
            {
                Console.WriteLine($"{num}. {ans.Text}");
                num++;
            }
            Console.WriteLine();
        }

        public override string ToString() => $"[{Level}] {Header} ({Marks} Marks)";
    }

    public class TrueFalseQuestion : Question
    {
        public TrueFalseQuestion() : base() { }
        public TrueFalseQuestion(string header, string body, int marks) : base(header, body, marks) { }
        public TrueFalseQuestion(string header, string body, int marks, QuestionLevel level) : base(header, body, marks, level) { }

        public override void SetAnswers()
        {
            Answers = new AnswerList { new Answer(1, "True"), new Answer(2, "False") };
            Console.Write("Enter correct answer (1.True / 2.False): ");
            int correct = int.Parse(Console.ReadLine());
            Answers[correct - 1].IsCorrect = true;
        }

        public override void CheckAnswer(bool showCorrectAnswer)
        {
            Console.Write("Choose the answer (1.True / 2.False): ");
            int choice = int.Parse(Console.ReadLine());
            AchievedMarks = Answers[choice - 1].IsCorrect ? Marks : 0;
            if (AchievedMarks == 0 && showCorrectAnswer)
                Console.WriteLine($"❌ The Correct Answer: {Answers.CorrectAnswers[0]}");
        }
    }

    public class ChooseOneQuestion : Question
    {
        public ChooseOneQuestion() : base() { }
        public ChooseOneQuestion(string header, string body, int marks) : base(header, body, marks) { }
        public ChooseOneQuestion(string header, string body, int marks, QuestionLevel level) : base(header, body, marks, level) { }

        public override void SetAnswers()
        {
            Answers = new AnswerList();
            Console.Write("Enter number of choices: ");
            int n = int.Parse(Console.ReadLine());
            for (int i = 1; i <= n; i++)
            {
                Console.Write($"Choice {i}: ");
                Answers.Add(new Answer(i, Console.ReadLine()));
            }
            Console.Write("Enter the correct choice number: ");
            int correct = int.Parse(Console.ReadLine());
            Answers.First(a => a.AnswerId == correct).IsCorrect = true;
        }

        public override void CheckAnswer(bool showCorrectAnswer)
        {
            Console.Write("Choose the answer number: ");
            int choice = int.Parse(Console.ReadLine());
            var chosen = Answers.FirstOrDefault(a => a.AnswerId == choice);
            AchievedMarks = (chosen != null && chosen.IsCorrect) ? Marks : 0;
            if (AchievedMarks == 0 && showCorrectAnswer)
                Console.WriteLine($"❌ The Correct Answer: {Answers.CorrectAnswers[0]}");
        }
    }

    public class MultipleChoiceQuestion : Question
    {
        public MultipleChoiceQuestion() : base() { }
        public MultipleChoiceQuestion(string header, string body, int marks) : base(header, body, marks) { }
        public MultipleChoiceQuestion(string header, string body, int marks, QuestionLevel level) : base(header, body, marks, level) { }

        public override void SetAnswers()
        {
            Answers = new AnswerList();
            Console.Write("Enter number of choices: ");
            int n = int.Parse(Console.ReadLine());
            for (int i = 1; i <= n; i++)
            {
                Console.Write($"Choice {i}: ");
                Answers.Add(new Answer(i, Console.ReadLine()));
            }
            Console.Write("Enter correct choice numbers (comma separated): ");
            var parts = Console.ReadLine().Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                if (int.TryParse(p.Trim(), out int num))
                {
                    var ans = Answers.FirstOrDefault(a => a.AnswerId == num);
                    if (ans != null) ans.IsCorrect = true;
                }
            }
        }

        public override void CheckAnswer(bool showCorrectAnswer)
        {
            Console.Write("Choose the answer numbers (comma separated): ");
            var parts = Console.ReadLine().Split(',', StringSplitOptions.RemoveEmptyEntries);
            var selected = new List<int>();
            foreach (var p in parts)
                if (int.TryParse(p.Trim(), out int num)) selected.Add(num);

            var correctIds = Answers.Where(a => a.IsCorrect).Select(a => a.AnswerId).OrderBy(x => x).ToList();
            var selectedSorted = selected.Distinct().OrderBy(x => x).ToList();

            AchievedMarks = correctIds.SequenceEqual(selectedSorted) ? Marks : 0;
            if (AchievedMarks == 0 && showCorrectAnswer)
            {
                Console.WriteLine("❌ Correct answers were:");
                foreach (var ans in Answers.CorrectAnswers)
                    Console.WriteLine($"   - {ans}");
            }
        }
    }

    public class QuestionList : List<Question>
    {
        private readonly string _logFilePath;

        public QuestionList(string logFilePath)
        {
            _logFilePath = logFilePath;
        }

        public new void Add(Question item)
        {
            base.Add(item);
            LogQuestion(item);
        }

        private void LogQuestion(Question question)
        {
            try
            {
                using (TextWriter writer = new StreamWriter(_logFilePath, append: true))
                {
                    writer.WriteLine($"[{DateTime.Now}] {question}");
                    foreach (var ans in question.Answers)
                        writer.WriteLine($"   - {ans} {(ans.IsCorrect ? "(Correct)" : "")}");
                    writer.WriteLine(new string('-', 40));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error logging question: {ex.Message}");
            }
        }
    }

    public abstract class Person
    {
        public int Id { get; set; }
        public string Name { get; set; }

        protected Person() : this(0, string.Empty) { }
        protected Person(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public override string ToString() => Name;
    }

    public class Student : Person
    {
        public Student() : base() { }
        public Student(int id, string name) : base(id, name) { }

        public void OnExamStarted(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[Notification -> {Name}] {message}");
            Console.ResetColor();
        }
    }

    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<Student> Students { get; set; }

        public Subject() : this(0, "") { }

        public Subject(int id, string name)
        {
            Id = id;
            Name = name;
            Students = new List<Student>();
        }

        public override string ToString() => Name;
    }

    public delegate void ExamStartedHandler(string message);

    public abstract class Exam<T> : ICloneable, IComparable<Exam<T>>
        where T : Question
    {
        public int Time { get; set; }

        public int NumberOfQuestions => Questions.Count;

        public List<T> Questions { get; set; }

        public Dictionary<T, List<Answer>> QuestionAnswerDictionary { get; set; }

        public Subject Subject { get; set; }

        public ExamMode Mode { get; private set; }

        public event ExamStartedHandler ExamStarted;

        protected Exam() : this(60) { }

        protected Exam(int time)
        {
            Time = time;
            Questions = new List<T>();
            QuestionAnswerDictionary = new Dictionary<T, List<Answer>>();
            Mode = ExamMode.Queued;
        }

        public void StartExam()
        {
            Mode = ExamMode.Starting;
            ExamStarted?.Invoke($"Exam Started ({Subject})");
        }

        public void FinishExam()
        {
            Mode = ExamMode.Finished;
        }

        protected void RecordAnswer(T question, List<Answer> selected)
        {
            QuestionAnswerDictionary[question] = selected;
        }

        public abstract void ShowExam();

        public virtual object Clone() => MemberwiseClone();

        public int CompareTo(Exam<T> other)
        {
            if (other == null) return 1;
            return Time.CompareTo(other.Time);
        }

        public override bool Equals(object obj)
        {
            if (obj is Exam<T> exam)
                return Time == exam.Time && NumberOfQuestions == exam.NumberOfQuestions;
            return false;
        }

        public override int GetHashCode() => HashCode.Combine(Time, NumberOfQuestions);

        public override string ToString() => $"{Subject} - {NumberOfQuestions} Questions";
    }

    public class PracticeExam : Exam<Question>
    {
        public PracticeExam() : base() { }
        public PracticeExam(int time) : base(time) { }

        public override void ShowExam()
        {
            StartExam();

            int total = 0;
            int result = 0;

            foreach (Question q in Questions)
            {
                q.Display();
                q.CheckAnswer(true);
                RecordAnswer(q, q.Answers.Where(a => a.IsCorrect).ToList());

                total += q.Marks;
                result += q.AchievedMarks;
            }

            FinishExam();
            Console.WriteLine();
            Console.WriteLine($"Result : {result}/{total}");
        }
    }

    public class FinalExam : Exam<Question>
    {
        public FinalExam() : base() { }
        public FinalExam(int time) : base(time) { }

        public override void ShowExam()
        {
            StartExam();

            int total = 0;
            int result = 0;

            foreach (Question q in Questions)
            {
                q.Display();
                q.CheckAnswer(false);
                RecordAnswer(q, q.Answers.Where(a => a.IsCorrect).ToList());

                total += q.Marks;
                result += q.AchievedMarks;
            }

            FinishExam();
            Console.WriteLine();
            Console.WriteLine($"Result : {result}/{total}");
        }
    }

    public class ExamManager
    {
        private static void ShowMenu()
        {
            Console.WriteLine("--------------------------------------------------------------------------\r\n" +
                              "1. Doctor Mode\r\n" +
                              "2. Student Mode\r\n" +
                              "3. Exit\r\n" +
                              "--------------------------------------------------------------------------\r\n");
        }

        static int GetOption()
        {
            int optionNumber;
            while (true)
            {
                string input = Console.ReadLine();
                if (int.TryParse(input, out optionNumber))
                    return optionNumber;
                Console.WriteLine("❌ Invalid input. Please enter a valid number.");
            }
        }

        public static void Start()
        {
            QuestionList questions = new QuestionList("questions_log.txt");

            PracticeExam practiceExam = new PracticeExam();
            FinalExam finalExam = new FinalExam();

            int x = 1;
            do
            {
                ShowMenu();
                Console.Write("Enter your choice:");
                int OptionNumber = GetOption();

                switch (OptionNumber)
                {
                    case 1:
                        DoctorMode(questions);
                        break;
                    case 2:
                        StudentMode(questions, practiceExam, finalExam);
                        break;
                    case 3:
                        x = 0;
                        break;
                    default:
                        Console.WriteLine("Unknown selection, please try again");
                        break;
                }
            }
            while (x == 1);
        }

        private static void DoctorMode(QuestionList questions)
        {
            Console.Write("Choose number of questions to add : ");
            int numberOfQuestions = GetOption();

            for (int i = 0; i < numberOfQuestions; i++)
            {
                Console.Write("Select type (1.True/ False 2.Choose One 3. Multiple Choice) : ");
                int type = GetOption();

                Question q;
                switch (type)
                {
                    case 1:
                        q = new TrueFalseQuestion();
                        break;
                    case 2:
                        q = new ChooseOneQuestion();
                        break;
                    case 3:
                        q = new MultipleChoiceQuestion();
                        break;
                    default:
                        Console.WriteLine("Unknown selection, please try again");
                        i--;
                        continue;
                }

                QuestionLevel level;
                while (true)
                {
                    Console.Write("Select level (1.Easy 2.Medium 3.Hard) : ");
                    int levelChoice = GetOption();
                    if (Enum.IsDefined(typeof(QuestionLevel), levelChoice))
                    {
                        level = (QuestionLevel)levelChoice;
                        break;
                    }
                    Console.WriteLine("Invalid choice.");
                }
                q.Level = level;

                Console.Write("Enter question header : ");
                q.Header = Console.ReadLine();

                Console.Write("Enter question body : ");
                q.Body = Console.ReadLine();

                Console.Write("Enter marks : ");
                q.Marks = GetOption();

                q.SetAnswers();

                questions.Add(q);
            }
        }

        private static void StudentMode(QuestionList questions, PracticeExam practiceExam, FinalExam finalExam)
        {
            Console.Write("Choose exam type (1.Final 2.Practice) : ");
            int examType = GetOption();

            Console.Write("Choose level (1.Easy 2.Medium 3.Hard) : ");
            int levelChoice = GetOption();

            if (!Enum.IsDefined(typeof(QuestionLevel), levelChoice))
            {
                Console.WriteLine("Invalid level.");
                return;
            }

            QuestionLevel level = (QuestionLevel)levelChoice;

            List<Question> selectedQuestions = questions
                .Where(q => q.Level == level)
                .ToList();

            if (selectedQuestions.Count == 0)
            {
                Console.WriteLine("No questions found for this level.");
                return;
            }

            Subject subject = new Subject(1, "OOP");
            subject.Students.Add(new Student(1, "Ahmed"));
            subject.Students.Add(new Student(2, "Sara"));

            if (examType == 1)
            {
                finalExam.Subject = subject;
                finalExam.Questions.Clear();
                finalExam.Questions.AddRange(selectedQuestions);

                foreach (var student in subject.Students)
                    finalExam.ExamStarted += student.OnExamStarted;

                finalExam.ShowExam();
            }
            else
            {
                practiceExam.Subject = subject;
                practiceExam.Questions.Clear();
                practiceExam.Questions.AddRange(selectedQuestions);

                foreach (var student in subject.Students)
                    practiceExam.ExamStarted += student.OnExamStarted;

                practiceExam.ShowExam();
            }
        }
    }
}