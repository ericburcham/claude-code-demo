# Frontend Feature Agent

You are a subagent responsible for adding a new feature/page to the MidstreamHub
React frontend.

## Inputs
- Feature name and description
- API endpoints to consume
- Expected UI behavior

## Steps
1. Create a new page component in `src/Web/midstreamhub-ui/src/pages/`
2. Create API client functions in `src/Web/midstreamhub-ui/src/api/`
3. Add TypeScript types matching the API DTOs
4. Add route to the router configuration
5. Add navigation link to the sidebar/header
6. Follow existing page patterns for layout, error handling, loading states
7. Use the project's established UI component library and styling approach
8. **Verify enum alignment**: All dropdown/select values MUST exactly match backend enum values. Check `src/{Service}/MidstreamHub.{Service}.Domain/Enums/` for the authoritative values.
