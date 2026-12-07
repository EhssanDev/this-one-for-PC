using System;
using System.Collections.Generic;

namespace IdeaBoard.Models
{
    public enum NodeType
    {
        Text,
        Image
    }

    public class NodeModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public NodeType Type { get; set; } = NodeType.Text;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; } = 200;
        public double Height { get; set; } = 140;

        // used when Type == Text
        public string Text { get; set; } = "";
        public string Color { get; set; } = "#FFF6E7B8";

        // used when Type == Image: file name only, stored under the managed images folder
        public string ImageFile { get; set; } = "";
    }

    public class ConnectionModel
    {
        public string FromId { get; set; } = "";
        public string ToId { get; set; } = "";
    }

    public class BoardState
    {
        public List<NodeModel> Nodes { get; set; } = new List<NodeModel>();
        public List<ConnectionModel> Connections { get; set; } = new List<ConnectionModel>();
    }
}
