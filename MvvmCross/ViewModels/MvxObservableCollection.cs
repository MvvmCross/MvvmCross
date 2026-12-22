// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using MvvmCross.Base;
using MvvmCross.Hosting;

namespace MvvmCross.ViewModels
{
    public class MvxObservableCollection<T>
        : ObservableCollection<T>
    {
        protected struct SuppressEventsDisposable : IDisposable
        {
            private readonly MvxObservableCollection<T> _collection;

            public SuppressEventsDisposable(MvxObservableCollection<T> collection)
            {
                _collection = collection;
                ++collection._suppressEvents;
            }

            public void Dispose()
            {
                --_collection._suppressEvents;
            }
        }

        private int _suppressEvents;

        /// <summary>
        /// Initializes a new instance of the <see cref="MvxObservableCollection{T}"/> class.
        /// </summary>
        public MvxObservableCollection()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MvxObservableCollection{T}"/> class.
        /// </summary>
        /// <param name="items">The collection from which the items are copied.</param>
        public MvxObservableCollection(IEnumerable<T> items)
            : base(items)
        {
        }

        protected virtual SuppressEventsDisposable SuppressEvents()
        {
            return new SuppressEventsDisposable(this);
        }

        public virtual bool EventsAreSuppressed
        {
            get { return _suppressEvents > 0; }
        }

        /// <summary>
        /// Raises the <see cref="E:System.Collections.ObjectModel.ObservableCollection`1.CollectionChanged"/> event with the provided event data.
        /// </summary>
        /// <param name="e">The event data to report in the event.</param>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            if (!EventsAreSuppressed)
            {
                InvokeOnMainThread(() => base.OnCollectionChanged(e));
            }
        }

        /// <summary>
        /// Adds the specified items collection to the current <see cref="MvxObservableCollection{T}"/> instance.
        /// </summary>
        /// <param name="items">The collection of items to be added.</param>
        /// <exception cref="ArgumentNullException">The items list is null.</exception>
        public virtual void AddRange(IEnumerable<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            int startingIndex = this.Items.Count;
            var itemsList = items.ToList();
            using (SuppressEvents())
            {
                foreach (var item in itemsList)
                {
                    Add(item);
                }
            }

            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, itemsList, startingIndex));
        }

        /// <summary>
        /// Inserts the specified items collection in the current <see cref="MvxObservableCollection{T}"/> instance at the specified index.
        /// </summary>
        /// <param name="index">The position where the collection of items should be inserted at.</param>
        /// <param name="items">The collection of items to be inserted.</param>
        /// <exception cref="ArgumentNullException">The items list is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Index incorrect.</exception>
        public virtual void InsertRange(int index, IEnumerable<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            int currentIndex = index;
            var itemsList = items.ToList();
            using (SuppressEvents())
            {
                foreach (var item in itemsList)
                {
                    InsertItem(currentIndex, item);
                    currentIndex++;
                }
            }

            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, itemsList, index));
        }

        /// <summary>
        /// Replaces the current <see cref="MvxObservableCollection{T}"/> instance items with the ones specified in the items collection, raising a single <see cref="NotifyCollectionChangedAction.Reset"/> event.
        /// </summary>
        /// <param name="items">The collection of items that will replace the current <see cref="MvxObservableCollection{T}"/> instance items.</param>
        /// <exception cref="ArgumentNullException">The items list is null.</exception>
        public virtual void ReplaceWith(IEnumerable<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            using (SuppressEvents())
            {
                Clear();
                AddRange(items);
            }

            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        /// <summary>
        /// Replaces <paramref name="oldSize"/> items starting at <paramref name="firstIndex"/> with the specified items.
        /// A single event is raised: <see cref="NotifyCollectionChangedAction.Replace"/> when the number of items stays the same,
        /// <see cref="NotifyCollectionChangedAction.Add"/> when no items are replaced,
        /// <see cref="NotifyCollectionChangedAction.Remove"/> when no new items are given, and
        /// <see cref="NotifyCollectionChangedAction.Reset"/> when the number of items changes and no single event can describe it.
        /// </summary>
        /// <remarks>
        /// Controls that only support single item notifications, like the WPF <c>ListCollectionView</c>, throw for events that hold more than one item.
        /// </remarks>
        /// <param name="items">The replacement items.</param>
        /// <param name="firstIndex">The index of the first item to replace.</param>
        /// <param name="oldSize">The number of existing items to replace. A negative number is treated as zero.</param>
        /// <exception cref="ArgumentNullException">The items list is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The range to replace is outside the collection. The collection is left unchanged.</exception>
        public virtual void ReplaceRange(IEnumerable<T> items, int firstIndex, int oldSize)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (oldSize < 0)
            {
                oldSize = 0;
            }

            if (firstIndex < 0 || firstIndex > Count)
            {
                throw new ArgumentOutOfRangeException(nameof(firstIndex));
            }

            if (oldSize > Count - firstIndex)
            {
                throw new ArgumentOutOfRangeException(nameof(oldSize));
            }

            // Read the items completely before changing anything. They may be a query over
            // this collection, and the copy is also what the event reports.
            var newItems = items.ToList();
            var newSize = newItems.Count;
            if (newSize == 0 && oldSize == 0)
            {
                return;
            }

            var args = CreateReplaceRangeEventArgs(newItems, firstIndex, oldSize);

            using (SuppressEvents())
            {
                var replacedSize = Math.Min(newSize, oldSize);
                for (var i = 0; i < replacedSize; i++)
                {
                    SetItem(firstIndex + i, newItems[i]);
                }

                // Add the items that did not replace an old one.
                for (var i = replacedSize; i < newSize; i++)
                {
                    Insert(firstIndex + i, newItems[i]);
                }

                // Remove the old items that were not replaced.
                for (var i = oldSize - 1; i >= newSize; i--)
                {
                    RemoveAt(firstIndex + i);
                }
            }

            OnCollectionChanged(args);
        }

        private NotifyCollectionChangedEventArgs CreateReplaceRangeEventArgs(List<T> newItems, int firstIndex, int oldSize)
        {
            var newSize = newItems.Count;
            if (oldSize == 0)
            {
                return new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, newItems, firstIndex);
            }

            if (newSize != 0 && newSize != oldSize)
            {
                return new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset);
            }

            // The old items are overwritten or removed, so they are captured before that happens.
            var oldItems = new T[oldSize];
            for (var i = 0; i < oldSize; i++)
            {
                oldItems[i] = this[firstIndex + i];
            }

            return newSize == 0
                ? new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, oldItems, firstIndex)
                : new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newItems, oldItems, firstIndex);
        }

        /// <summary>
        /// Switches the current <see cref="MvxObservableCollection{T}"/> instance items with the ones specified in the items collection, raising the minimum required change events.
        /// </summary>
        /// <param name="items">The collection from which the items are copied.</param>
        /// <exception cref="ArgumentNullException">The items list is null.</exception>
        public virtual void SwitchTo(IEnumerable<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            var itemIndex = 0;
            var count = Count;

            foreach (var item in items)
            {
                if (itemIndex >= count)
                {
                    Add(item);
                }
                else if (!Equals(this[itemIndex], item))
                {
                    this[itemIndex] = item;
                }

                itemIndex++;
            }

            while (count > itemIndex)
            {
                RemoveAt(--count);
            }
        }

        /// <summary>
        /// Removes the first occurrence of each of the specified items from the current <see cref="MvxObservableCollection{T}"/> instance.
        /// A single event is raised: <see cref="NotifyCollectionChangedAction.Remove"/> when the removed items are next to each other,
        /// otherwise <see cref="NotifyCollectionChangedAction.Reset"/>. No event is raised when none of the items is in the collection.
        /// </summary>
        /// <remarks>
        /// Controls that only support single item notifications, like the WPF <c>ListCollectionView</c>, throw for events that hold more than one item.
        /// </remarks>
        /// <param name="items">The collection which items will be removed.</param>
        /// <exception cref="ArgumentNullException">The items list is null.</exception>
        public virtual void RemoveItems(IEnumerable<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            // Nothing is removed while the items are read, so they may be a query over this collection.
            BitArray toRemove = null;
            var removeCount = 0;
            var firstIndex = int.MaxValue;
            var lastIndex = -1;
            foreach (var item in items)
            {
                var index = IndexOf(item);

                // An item that is listed more than once removes its next occurrence.
                while (index >= 0 && toRemove != null && toRemove[index])
                {
                    index = IndexOf(item, index + 1);
                }

                if (index < 0)
                {
                    continue;
                }

                toRemove ??= new BitArray(Count);
                toRemove[index] = true;
                removeCount++;
                firstIndex = Math.Min(firstIndex, index);
                lastIndex = Math.Max(lastIndex, index);
            }

            if (removeCount == 0)
            {
                return;
            }

            var isBlock = lastIndex - firstIndex + 1 == removeCount;
            var removedItems = isBlock ? new T[removeCount] : Array.Empty<T>();
            for (var i = 0; i < removedItems.Length; i++)
            {
                removedItems[i] = this[firstIndex + i];
            }

            using (SuppressEvents())
            {
                for (var index = lastIndex; index >= firstIndex; index--)
                {
                    if (toRemove[index])
                    {
                        RemoveAt(index);
                    }
                }
            }

            OnCollectionChanged(isBlock
                ? new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removedItems, firstIndex)
                : new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        private int IndexOf(T item, int startIndex)
        {
            var comparer = EqualityComparer<T>.Default;
            for (var index = startIndex; index < Count; index++)
            {
                if (comparer.Equals(this[index], item))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        /// Removes the current <see cref="MvxObservableCollection{T}"/> instance items of the ones specified in the range, raising the minimum required change events.
        /// </summary>
        /// <param name="start">The start index.</param>
        /// <param name="count">The count of items to remove.</param>
        /// <exception cref="ArgumentOutOfRangeException">Start index or count incorrect.</exception>
        public virtual void RemoveRange(int start, int count)
        {
            if (start < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(start));
            }

            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            var end = start + count - 1;

            if (end < 0 || end > Count)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            var removedItems = new List<T>(count);
            for (var i = start; i <= end; i++)
            {
                removedItems.Add(this[i]);
            }

            using (SuppressEvents())
            {
                for (var i = end; i >= start; i--)
                {
                    RemoveAt(i);
                }
            }

            OnCollectionChanged(
                new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removedItems, start));
        }

        private IMvxMainThreadAsyncDispatcher _dispatcher;

        protected virtual Task InvokeOnMainThread(Action action)
        {
            if (_dispatcher != null)
                return _dispatcher.ExecuteOnMainThreadAsync(action);

            _dispatcher = MvxHost.Current?.Services.GetService<IMvxMainThreadAsyncDispatcher>();
            if (_dispatcher == null)
                return Task.CompletedTask;

            return _dispatcher.ExecuteOnMainThreadAsync(action);
        }

        protected async override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            await InvokeOnMainThread(() => base.OnPropertyChanged(e));
        }
    }
}
