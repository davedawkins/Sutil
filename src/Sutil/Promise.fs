namespace Sutil

open System
open Fable.Core

/// <summary>
/// Support for <c>IObservable&lt;Promise&lt;T>></c>
/// </summary>
[<AutoOpen>]
module ObservablePromise =

    [<RequireQualifiedAccess>]
    type PromiseState<'T> =
        | Waiting
        | Result of 'T
        | Error of Exception
        with override __.ToString() = match __ with Waiting -> "Waiting" | Result _ -> "Result" | Error x -> "Error " + x.Message

    type ObservablePromise<'T>(p : JS.Promise<'T>) =
        // Disposed by whoever binds it: the store registry holds every store until it is
        let store = Store.make PromiseState.Waiting

        let run () =
                store <~ PromiseState.Waiting
                p |> Promise.map (fun v -> store <~ PromiseState.Result v)
                  |> Promise.catch (fun x -> store <~ PromiseState.Error x)
                  |> ignore

        do
            run()

        interface IObservable<PromiseState<'T>> with
            member this.Subscribe(observer: IObserver<PromiseState<'T>>) = store.Subscribe(observer)

        interface IDisposable with
            member _.Dispose() = store.Dispose()

    type JS.Promise<'T> with
        member self.ToObservable() : ObservablePromise<'T> =
            new ObservablePromise<'T>(self)

