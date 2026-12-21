namespace AngleSharp.Dom
{
    using System;

    /// <summary>
    /// Represents a reference to an entity.
    /// </summary>
    sealed class EntityReference : Node
    {
        private readonly String _name;

        #region ctor

        /// <summary>
        /// Creates a new entity node.
        /// </summary>
        internal EntityReference(Document owner)
            : this(owner, String.Empty)
        {
        }

        /// <summary>
        /// Creates a new entity node.
        /// </summary>
        /// <param name="owner">The initial owner.</param>
        /// <param name="name">Name of the entity reference.</param>
        internal EntityReference(Document owner, String name)
            : base(owner, NodeType.EntityReference)
        {
            _name = name ?? String.Empty;
        }

        #endregion

        #region Name

        /// <inheritdoc />
        public override String NodeName => _name;

        #endregion

        #region Methods

        public override Node Clone(Document owner, Boolean deep)
        {
            var node = new EntityReference(owner, NodeName);
            CloneNode(node, owner, deep);
            return node;
        }

        #endregion
    }
}
