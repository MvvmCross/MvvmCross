// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections;
using System.Collections.Specialized;
using System.Threading.Tasks;
using MvvmCross.Base;
using MvvmCross.Tests;
using MvvmCross.ViewModels;

namespace MvvmCross.UnitTest.ViewModels
{
    [ClassDataSource<NavigationTestFixture>(Shared = SharedType.Keyed, Key = "MvxTest")]
    public class MvxObservableCollectionTest
    {
        readonly NavigationTestFixture _fixture;

        public MvxObservableCollectionTest(NavigationTestFixture fixture)
        {
            _fixture = fixture;
            _fixture.ClearAll();
            _fixture.Ioc.RegisterSingleton<IMvxMainThreadAsyncDispatcher>(new DummyDispatcher());
        }

        public class DummyDispatcher : IMvxMainThreadAsyncDispatcher
        {
            public bool IsOnMainThread => true;

            public Task ExecuteOnMainThreadAsync(Action action, bool maskExceptions = true)
            {
                action?.Invoke();
                return Task.CompletedTask;
            }

            public Task ExecuteOnMainThreadAsync(Func<Task> action, bool maskExceptions = true)
            {
                return action?.Invoke();
            }
        }

        [Test]
        public async Task AddRangeSuppressesChangesTest()
        {
            var collection = new MvxObservableCollection<string>();
            var invokeCount = 0;
            collection.CollectionChanged += (s, e) =>
            {
                invokeCount++;
            };

            collection.Add("Foo");

            await Assert.That(invokeCount).IsEqualTo(1);
            await Assert.That(collection).Contains("Foo");

            var newItems = new[] { "Bar", "Baz", "Herp", "Derp" };
            collection.AddRange(newItems);

            await Assert.That(invokeCount).IsEqualTo(2);

            foreach (var item in newItems)
                await Assert.That(collection).Contains(item);
        }

        [Test]
        public async Task AddRangeIsAddActionTest()
        {
            var collection = new MvxObservableCollection<string>();
            var events = new List<NotifyCollectionChangedEventArgs>();
            collection.CollectionChanged += (s, e) => events.Add(e);
            collection.AddRange(new[] { "Bar", "Baz", "Herp", "Derp" });
            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Add);
        }

        [Test]
        public async Task ValidateStartingIndexOnAddRangeTest()
        {
            var collection = new MvxObservableCollection<string>();
            var newItems = new[] { "Bar", "Baz", "Herp", "Derp" };

            var events = new List<NotifyCollectionChangedEventArgs>();
            collection.CollectionChanged += (s, e) => events.Add(e);

            collection.AddRange(newItems);
            var firstChange = await Assert.That(events).HasSingleItem();
            await Assert.That(firstChange.NewStartingIndex).IsEqualTo(0);
            await Assert.That(firstChange.NewItems.Count).IsEqualTo(newItems.Length);
            await Assert.That(firstChange.OldItems).IsNull();
            var newStartIndex = collection.Count;

            events.Clear();
            collection.AddRange(newItems);
            var secondChange = await Assert.That(events).HasSingleItem();
            await Assert.That(secondChange.NewStartingIndex).IsEqualTo(newStartIndex);
            await Assert.That(secondChange.NewItems.Count).IsEqualTo(newItems.Length);
        }

        [Test]
        public void AddRangeThrowsArgumentNullExceptionOnNullInput()
        {
            var collection = new MvxObservableCollection<string>();
            Assert.Throws<ArgumentNullException>(() => collection.AddRange(null));
        }

        [Test]
        [Arguments(-1, 0, new[] { "foo" })]
        [Arguments(0, 4, new[] { "foo", "bar", "baz" })]
        [Arguments(0, 0, new[] { "foo" })]
        [Arguments(0, -1, new[] { "foo" })]
        public void RemoveRangeThrowsArgumentOutOfRangeTest(int start, int count, string[] items)
        {
            var collection = new MvxObservableCollection<string>(items);

            Assert.Throws<ArgumentOutOfRangeException>(() => collection.RemoveRange(start, count));
        }

        [Test]
        public void RemoveItemThrowsArgumentNullTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "foo" });

            Assert.Throws<ArgumentNullException>(() => collection.RemoveItems(null));
        }

        [Test]
        public async Task ReplaceRangeWithSameSizeRaisesSingleReplaceTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d" });
            var events = Record(collection);

            collection.ReplaceRange(new[] { "x", "y" }, 1, 2);

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Replace);
            await Assert.That(change.NewStartingIndex).IsEqualTo(1);
            await Assert.That(change.OldStartingIndex).IsEqualTo(1);
            await Assert.That(Join(change.NewItems)).IsEqualTo("x,y");
            await Assert.That(Join(change.OldItems)).IsEqualTo("b,c");
            await Assert.That(Join(collection)).IsEqualTo("a,x,y,d");
        }

        [Test]
        public async Task ReplaceRangeWithoutOldItemsRaisesSingleAddTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b" });
            var events = Record(collection);

            collection.ReplaceRange(new[] { "x", "y" }, 1, 0);

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Add);
            await Assert.That(change.NewStartingIndex).IsEqualTo(1);
            await Assert.That(Join(change.NewItems)).IsEqualTo("x,y");
            await Assert.That(Join(collection)).IsEqualTo("a,x,y,b");
        }

        [Test]
        public async Task ReplaceRangeWithoutNewItemsRaisesSingleRemoveTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d" });
            var events = Record(collection);

            collection.ReplaceRange(Array.Empty<string>(), 1, 2);

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
            await Assert.That(change.OldStartingIndex).IsEqualTo(1);
            await Assert.That(Join(change.OldItems)).IsEqualTo("b,c");
            await Assert.That(Join(collection)).IsEqualTo("a,d");
        }

        [Test]
        [Arguments(new[] { "x" }, 0, 3, "x,d")]
        [Arguments(new[] { "x", "y", "z" }, 0, 2, "x,y,z,c,d")]
        public async Task ReplaceRangeWithDifferentSizesRaisesSingleResetTest(
            string[] newItems, int firstIndex, int oldSize, string expected)
        {
            // Replace + Add/Remove events would describe states the collection never was
            // in once the change is applied, which UIKit and RecyclerView reject.
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d" });
            var events = Record(collection);

            collection.ReplaceRange(newItems, firstIndex, oldSize);

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Reset);
            await Assert.That(Join(collection)).IsEqualTo(expected);
        }

        [Test]
        public async Task ReplaceRangeEnumeratesLazyItemsOnceTest()
        {
            var enumerations = 0;
            IEnumerable<string> Lazy()
            {
                enumerations++;
                yield return "x";
                yield return "y";
            }

            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c" });

            collection.ReplaceRange(Lazy(), 0, 2);

            await Assert.That(enumerations).IsEqualTo(1);
            await Assert.That(Join(collection)).IsEqualTo("x,y,c");
        }

        [Test]
        public async Task ReplaceRangeWithQueryOverTheCollectionTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c" });
            var events = Record(collection);

            collection.ReplaceRange(collection.Select(item => item.ToUpperInvariant()), 0, 3);

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Replace);
            await Assert.That(Join(change.OldItems)).IsEqualTo("a,b,c");
            await Assert.That(Join(collection)).IsEqualTo("A,B,C");
        }

        [Test]
        [Arguments(-1, 1, 2)]
        [Arguments(3, 0, 2)]
        [Arguments(1, 5, 2)]
        [Arguments(1, 5, 6)]
        [Arguments(1, int.MaxValue, 2)]
        public async Task ReplaceRangeOutsideTheCollectionThrowsAndLeavesItUnchangedTest(
            int firstIndex, int oldSize, int newItemCount)
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b" });
            var events = Record(collection);
            var newItems = Enumerable.Range(0, newItemCount).Select(i => "n" + i).ToArray();

            Assert.Throws<ArgumentOutOfRangeException>(() => collection.ReplaceRange(newItems, firstIndex, oldSize));

            await Assert.That(Join(collection)).IsEqualTo("a,b");
            await Assert.That(events.Count).IsEqualTo(0);
        }

        [Test]
        public async Task ReplaceRangeTreatsNegativeOldSizeAsZeroTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b" });
            var events = Record(collection);

            collection.ReplaceRange(new[] { "x" }, 1, -1);

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Add);
            await Assert.That(Join(collection)).IsEqualTo("a,x,b");
        }

        [Test]
        public async Task RemoveItemsRaisesSingleRemoveForOneItemTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c" });
            var events = Record(collection);

            collection.RemoveItems(new[] { "b" });

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
            await Assert.That(change.OldStartingIndex).IsEqualTo(1);
            await Assert.That(Join(change.OldItems)).IsEqualTo("b");
            await Assert.That(Join(collection)).IsEqualTo("a,c");
        }

        [Test]
        public async Task RemoveItemsRaisesSingleRemoveForContiguousItemsTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d" });
            var events = Record(collection);

            // Listed out of order: the event still describes the block in collection order.
            collection.RemoveItems(new[] { "c", "b" });

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
            await Assert.That(change.OldStartingIndex).IsEqualTo(1);
            await Assert.That(Join(change.OldItems)).IsEqualTo("b,c");
            await Assert.That(Join(collection)).IsEqualTo("a,d");
        }

        [Test]
        public async Task RemoveItemsRaisesSingleResetForNonContiguousItemsTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d", "e" });
            var events = Record(collection);

            collection.RemoveItems(new[] { "a", "c", "e" });

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Reset);
            await Assert.That(Join(collection)).IsEqualTo("b,d");
        }

        [Test]
        public async Task RemoveItemsRaisesNoEventWhenNothingIsRemovedTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b" });
            var events = Record(collection);

            collection.RemoveItems(new[] { "q" });
            collection.RemoveItems(Array.Empty<string>());

            await Assert.That(events.Count).IsEqualTo(0);
            await Assert.That(Join(collection)).IsEqualTo("a,b");
        }

        [Test]
        public async Task RemoveItemsRemovesOnlyTheFirstOccurrenceOfAListedItemTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "a" });
            var events = Record(collection);

            collection.RemoveItems(new[] { "a" });

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
            await Assert.That(change.OldStartingIndex).IsEqualTo(0);
            await Assert.That(Join(change.OldItems)).IsEqualTo("a");
            await Assert.That(Join(collection)).IsEqualTo("b,a");
        }

        [Test]
        public async Task RemoveItemsRemovesDuplicatesAsOftenAsTheyAreListedTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "a", "b" });
            var events = Record(collection);

            collection.RemoveItems(new[] { "a", "a" });

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
            await Assert.That(change.OldStartingIndex).IsEqualTo(0);
            await Assert.That(Join(change.OldItems)).IsEqualTo("a,a");
            await Assert.That(Join(collection)).IsEqualTo("b");
        }

        [Test]
        public async Task RemoveItemsWithQueryOverTheCollectionTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d" });
            var events = Record(collection);

            collection.RemoveItems(collection.Where(item => item == "b" || item == "c"));

            var change = await Assert.That(events).HasSingleItem();
            await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
            await Assert.That(Join(change.OldItems)).IsEqualTo("b,c");
            await Assert.That(Join(collection)).IsEqualTo("a,d");
        }

        [Test]
        public async Task RangeChangeEventsReproduceTheCollectionWhenReplayedTest()
        {
            var collection = new MvxObservableCollection<string>(new[] { "a", "b", "c", "d", "e", "f" });
            var mirror = new EventReplayMirror(collection);

            collection.ReplaceRange(new[] { "x", "y" }, 1, 2); // Replace
            collection.ReplaceRange(new[] { "p", "q" }, 3, 0); // Add
            collection.ReplaceRange(Array.Empty<string>(), 0, 1); // Remove
            collection.ReplaceRange(new[] { "m" }, 1, 3); // Reset, sizes differ
            collection.RemoveItems(new[] { "d", "e" }); // Remove
            collection.RemoveItems(new[] { "x", "f" }); // Reset, not contiguous

            await Assert.That(Join(collection)).IsEqualTo("m");
            await Assert.That(Join(mirror.Items)).IsEqualTo("m");
            await Assert.That(mirror.PayloadsMatch).IsTrue();
            await Assert.That(mirror.EventCount).IsEqualTo(6);
            await Assert.That(mirror.ResetCount).IsEqualTo(2);
        }

        private static List<NotifyCollectionChangedEventArgs> Record(MvxObservableCollection<string> collection)
        {
            var events = new List<NotifyCollectionChangedEventArgs>();
            collection.CollectionChanged += (s, e) => events.Add(e);
            return events;
        }

        private static string Join(IEnumerable items) => string.Join(",", items.Cast<object>());

        // Applies the events like a bound list would and checks the old items they carry.
        private sealed class EventReplayMirror
        {
            private readonly MvxObservableCollection<string> _source;

            public EventReplayMirror(MvxObservableCollection<string> source)
            {
                _source = source;
                Items = new List<string>(source);
                source.CollectionChanged += OnCollectionChanged;
            }

            public List<string> Items { get; }
            public int EventCount { get; private set; }
            public int ResetCount { get; private set; }
            public bool PayloadsMatch { get; private set; } = true;

            private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
            {
                EventCount++;
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        Items.InsertRange(e.NewStartingIndex, e.NewItems.Cast<string>());
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        PayloadsMatch &= OldItemsAreAt(e);
                        Items.RemoveRange(e.OldStartingIndex, e.OldItems.Count);
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        PayloadsMatch &= e.NewItems.Count == e.OldItems.Count && OldItemsAreAt(e);
                        for (var i = 0; i < e.NewItems.Count; i++)
                        {
                            Items[e.NewStartingIndex + i] = (string)e.NewItems[i];
                        }
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        ResetCount++;
                        Items.Clear();
                        Items.AddRange(_source);
                        break;
                }
            }

            private bool OldItemsAreAt(NotifyCollectionChangedEventArgs e) =>
                Items.Skip(e.OldStartingIndex).Take(e.OldItems.Count).SequenceEqual(e.OldItems.Cast<string>());
        }
    }
}
