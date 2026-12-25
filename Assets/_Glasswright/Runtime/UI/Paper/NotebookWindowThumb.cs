using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>Uma das "Janelas feitas": a miniatura do vitral entregue ou uma moldura tracejada com a palavra.</summary>
    public sealed class NotebookWindowThumb
    {
        /// <summary>A pintura do vitral; null mostra <see cref="Mark"/>.</summary>
        public RenderTexture Picture { get; set; }

        /// <summary>A largura e a altura do vitral, para a proporção da miniatura.</summary>
        public Vector2 WindowSize { get; set; }

        /// <summary>"?", "nova" ou "em obra".</summary>
        public string Mark { get; set; }

        /// <summary>O nome da encomenda, ou null na que ainda não chegou.</summary>
        public string Title { get; set; }
    }
}
