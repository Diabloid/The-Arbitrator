using System.Collections.Generic;

namespace BehaviorTree
{
    public enum NodeState
    {
        RUNNING,
        SUCCESS,
        FAILURE
    }

    // Базовий клас для всіх вузлів дерева поведінки
    public class Node
    {
        protected NodeState state;                          // Поточний стан вузла
        public Node parent;                                 // Посилання на батьківський вузл
        protected List<Node> children = new List<Node>();   // Список дочірніх вузлів

        // Конструктор: додаємо дітей
        public Node() { parent = null; }
        public Node(List<Node> children) { Attach(children); }

        public void Attach(List<Node> children)
        {
            foreach (Node child in children)
            {
                child.parent = this;
                this.children.Add(child);
            }
        }

        public virtual NodeState Evaluate() => NodeState.FAILURE;

        // Зберігання даних
        private Dictionary<string, object> _dataContext = new Dictionary<string, object>();

        public void SetData(string key, object value)
        {
            _dataContext[key] = value;
        }

        // Лінійний пошук вгору по дереву O(N) без квадратичної рекурсії
        public object GetData(string key)
        {
            for (Node current = this; current != null; current = current.parent)
            {
                if (current._dataContext.TryGetValue(key, out object value) && value != null)
                {
                    return value;
                }
            }
            return null;
        }

        // Лінійне очищення ключа вгору по дереву O(N)
        public bool ClearData(string key)
        {
            for (Node current = this; current != null; current = current.parent)
            {
                if (current._dataContext.Remove(key))
                {
                    return true;
                }
            }
            return false;
        }
    }
}