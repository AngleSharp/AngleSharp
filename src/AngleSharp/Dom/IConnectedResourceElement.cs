namespace AngleSharp.Dom
{
    /// <summary>
    /// An element that fetches its resource or runs only while it is in a document (as an iframe,
    /// an object, an embed or a script does), which gets told once it got there.
    /// </summary>
    interface IConnectedResourceElement
    {
        /// <summary>
        /// Runs the insertion steps of the element: it was inserted into a document, possibly
        /// as part of a subtree.
        /// </summary>
        void OnConnected();
    }
}
