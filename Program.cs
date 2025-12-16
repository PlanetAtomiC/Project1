using System;
using System.Collections.Generic;
using System.Linq;

namespace std
{
    class Project1
    {
        //function to split input into usable elements.
        static List<string> ParseTokens(string input)
        {
            //splitting the input into usable individual elements.
            input = input.Replace("(", " ( ");
            input = input.Replace(")", " ) ");
            input = input.Replace("+", " + ");
            input = input.Replace("-", " - ");
            input = input.Replace("*", " * ");
            input = input.Replace("/", " / ");
            input = input.Replace("^", " ^ ");

            input = input.Replace("and", " and ", StringComparison.OrdinalIgnoreCase);
            input = input.Replace("or", " or ", StringComparison.OrdinalIgnoreCase);
            input = input.Replace("not", " not ", StringComparison.OrdinalIgnoreCase);

            input = input.Replace("&&", " && ");
            input = input.Replace("||", " || ");
            input = input.Replace("!", " ! ");

            // relational operators – do multi-char ones first
            input = input.Replace("=!", " != "); 
            input = input.Replace(">=", " >= ");
            input = input.Replace("<=", " <= ");
            input = input.Replace("==", " == ");
            input = input.Replace("!=", " != ");
            input = input.Replace("=", " = ");
            input = input.Replace(">", " > ");
            input = input.Replace("<", " < ");

            return input.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        static bool IsMathOperator(string op)
        {
            //Check for arithmetic operators
            return op == "+" || op == "-" || op == "/" || op == "*" || op == "^";
        }

        static bool IsRelationalOperator(string op)
        {
            op = op.ToLower();
            return op == ">" || op == "<" || op == ">=" || op == "<=" ||
                   op == "==" || op == "!=" || op == "=";
        }

        static bool IsBooleanOperator(string op)
        {
            //Check for logical and relational operators
            op = op.ToLower();
            return op == "&&" || op == "||" || op == "!" ||
                   op == "and" || op == "or" || op == "not" ||
                   IsRelationalOperator(op);
        }

        static int GetMathPrecedence(string op)
        {
            // establashing operator precedence by attributing values.
            if (op == "^") return 3;
            if (op == "*" || op == "/") return 2;
            if (op == "+" || op == "-") return 1;
            return 0;
        }

        static int GetBooleanPrecedence(string op)
        {
            op = op.ToLower();
            //Boolean precedence
            if (op == "!" || op == "not") return 4;
            if (IsRelationalOperator(op)) return 3;
            if (op == "&&" || op == "and") return 2;
            if (op == "||" || op == "or") return 1;
            return 0;
        }

        static void ApplyMathOperator(Stack<double> stack, string op)
        {
            if (stack.Count < 2)
                throw new InvalidOperationException("Not enough operands for binary operator: " + op);

            double right = stack.Pop();
            double left = stack.Pop();

            switch (op)
            {
                case "+": stack.Push(left + right); break;
                case "-": stack.Push(left - right); break;
                case "*": stack.Push(left * right); break;
                case "/":
                    // simple check – avoid crash on divide by zero
                    stack.Push(right == 0 ? 0 : left / right);
                    break;
                case "^": stack.Push(Math.Pow(left, right)); break;
                default:
                    throw new InvalidOperationException("Unexpected arithmetic operator: " + op);
            }
        }

        static void ApplyBooleanOperator(Stack<bool> stack, Stack<double> rel, string op)
        {
            op = op.ToLower();

            // unary NOT
            if (op == "!" || op == "not")
            {
                if (stack.Count < 1)
                    throw new InvalidOperationException("Missing operand for NOT operator: " + op);
                bool v = stack.Pop();
                stack.Push(!v);
                return;
            }

            //Handle relational operators
            if (IsRelationalOperator(op))
            {
                if (rel.Count < 2)
                    throw new InvalidOperationException("Not enough numeric operands for relational operator: " + op);

                double right = rel.Pop();
                double left = rel.Pop();
                bool result = false;

                switch (op)
                {
                    case ">": result = left > right; break;
                    case "<": result = left < right; break;
                    case ">=": result = left >= right; break;
                    case "<=": result = left <= right; break;
                    case "==":
                    case "=": result = left == right; break;
                    case "!=": result = left != right; break;
                }

                stack.Push(result);
                return;
            }

            //Handle binary logical operators
            if (stack.Count < 2)
                throw new InvalidOperationException("Not enough boolean operands for logical operator: " + op);

            bool r = stack.Pop();
            bool l = stack.Pop();

            switch (op)
            {
                case "&&":
                case "and": stack.Push(l && r); break;

                case "||":
                case "or": stack.Push(l || r); break;

                default:
                    throw new InvalidOperationException("Unknown boolean operator: " + op);
            }
        }

        static double EvaluateArithmeticExpression(List<string> tokens, Dictionary<string, double> vars)
        {
            Stack<double> values = new Stack<double>();
            Stack<string> ops = new Stack<string>();

            string prevToken = null;

            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i];

                // detect unary + / - (start of expression, after ( or after another operator)
                bool isUnarySign =
                    (token == "+" || token == "-") &&
                    (prevToken == null ||
                     prevToken == "(" ||
                     IsMathOperator(prevToken));

                if (double.TryParse(token, out double num))
                {
                    values.Push(num);
                }
                else if (char.IsLetter(token[0]) &&
                         !IsBooleanOperator(token) &&
                         token.ToLower() != "true" &&
                         token.ToLower() != "false")
                {
                    if (!vars.ContainsKey(token))
                    {
                        Console.Write($"{token} = ");
                        vars[token] = double.Parse(Console.ReadLine());
                    }
                    values.Push(vars[token]);
                }
                else if (token == "(")
                {
                    ops.Push(token);
                }
                else if (token == ")")
                {
                    while (ops.Count > 0 && ops.Peek() != "(")
                        ApplyMathOperator(values, ops.Pop());

                    if (ops.Count == 0 || ops.Peek() != "(")
                        throw new InvalidOperationException("Mismatched or missing opening parenthesis in arithmetic expression.");

                    ops.Pop();
                }
                else if (IsMathOperator(token))
                {
                    if (isUnarySign)
                    {
                        if (token == "+")
                        {
                            // unary plus: no effect, skip
                            prevToken = token;
                            continue;
                        }
                        else if (token == "-")
                        {
                            // unary minus: treat as 0 - ...
                            values.Push(0);
                        }
                    }

                    while (ops.Count > 0 && ops.Peek() != "(" &&
                           GetMathPrecedence(ops.Peek()) >= GetMathPrecedence(token))
                    {
                        ApplyMathOperator(values, ops.Pop());
                    }

                    ops.Push(token);
                }
                else
                {
                    throw new InvalidOperationException("Unknown token in arithmetic expression: " + token);
                }

                prevToken = token;
            }

            while (ops.Count > 0)
            {
                if (ops.Peek() == "(")
                    throw new InvalidOperationException("Mismatched or missing closing parenthesis in arithmetic expression.");

                ApplyMathOperator(values, ops.Pop());
            }

            if (values.Count != 1)
                throw new InvalidOperationException("Invalid arithmetic expression structure.");

            return values.Pop();
        }

        static bool EvaluateBooleanExpression(List<string> tokens, Dictionary<string, double> numericVars)
        {
            Stack<bool> boolVals = new Stack<bool>();
            Stack<double> relVals = new Stack<double>(); // operands of relational operators
            Stack<string> ops = new Stack<string>();

            // separate dictionary for Boolean variables
            Dictionary<string, bool> boolVars = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i];
                string t = token.ToLower();

                if (t == "true" || t == "false")
                {
                    boolVals.Push(t == "true");
                }
                else if (double.TryParse(token, out double num))
                {
                    relVals.Push(num);
                }
                else if (char.IsLetter(token[0]) &&
                         !IsBooleanOperator(token) &&
                         t != "true" && t != "false")
                {
                    // decide if this variable is numeric (used in relational) or Boolean (used directly in and/or/not)
                    bool relationalContext =
                        (i + 1 < tokens.Count && IsRelationalOperator(tokens[i + 1])) ||
                        (i > 0 && IsRelationalOperator(tokens[i - 1]));

                    if (relationalContext)
                    {
                        if (!numericVars.ContainsKey(token))
                        {
                            Console.Write($"{token} = ");
                            numericVars[token] = double.Parse(Console.ReadLine());
                        }
                        relVals.Push(numericVars[token]);
                    }
                    else
                    {
                        if (!boolVars.ContainsKey(token))
                        {
                            Console.Write($"{token} (true/false) = ");
                            boolVars[token] = bool.Parse(Console.ReadLine());
                        }
                        boolVals.Push(boolVars[token]);
                    }
                }
                else if (token == "(")
                {
                    ops.Push(token);
                }
                else if (token == ")")
                {
                    while (ops.Count > 0 && ops.Peek() != "(")
                        ApplyBooleanOperator(boolVals, relVals, ops.Pop());

                    if (ops.Count == 0 || ops.Peek() != "(")
                        throw new InvalidOperationException("Mismatched or missing opening parenthesis in boolean expression.");

                    ops.Pop();
                }
                else if (IsBooleanOperator(token))
                {
                    while (ops.Count > 0 && ops.Peek() != "(" &&
                           GetBooleanPrecedence(ops.Peek()) >= GetBooleanPrecedence(token))
                    {
                        ApplyBooleanOperator(boolVals, relVals, ops.Pop());
                    }

                    ops.Push(token);
                }
                else
                {
                    throw new InvalidOperationException("Unknown token in boolean expression: " + token);
                }
            }

            while (ops.Count > 0)
            {
                if (ops.Peek() == "(")
                    throw new InvalidOperationException("Mismatched or missing closing parenthesis in boolean expression.");

                ApplyBooleanOperator(boolVals, relVals, ops.Pop());
            }

            if (boolVals.Count != 1)
                throw new InvalidOperationException("Invalid boolean expression structure.");

            return boolVals.Pop();
        }

        static void Main(string[] args)
        {
            Console.WriteLine("Enter an arithmetic or Boolean expression:\n");
            string input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                Console.WriteLine("No input detected.\n");
                return;
            }

            try
            {
                var tokens = ParseTokens(input);
                var vars = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

                //determine if its a boolean expression
                bool isBoolean = tokens.Any(t =>
                    t.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                    t.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                    IsBooleanOperator(t));

                if (isBoolean)
                {
                    bool result = EvaluateBooleanExpression(tokens, vars);
                    Console.WriteLine($"Result: {result}");
                }
                else
                {
                    double result = EvaluateArithmeticExpression(tokens, vars);
                    Console.WriteLine($"Result: {result}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }
        }
    }
}
// To-Do List: Add ability for the program to understand and or tue. (Done)
