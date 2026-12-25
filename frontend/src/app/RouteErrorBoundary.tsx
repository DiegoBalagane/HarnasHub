import { Component, type PropsWithChildren } from 'react'
import { ErrorState } from '../components/ui/ErrorState'

/** Keeps the navigation usable when a page fails to load (e.g. its code chunk cannot be fetched). */
export class RouteErrorBoundary extends Component<PropsWithChildren, { failed: boolean }> {
  state = { failed: false }

  static getDerivedStateFromError() {
    return { failed: true }
  }

  render() {
    if (this.state.failed) {
      return (
        <ErrorState message="Nie udało się otworzyć tej strony." onRetry={() => window.location.reload()} />
      )
    }
    return this.props.children
  }
}
