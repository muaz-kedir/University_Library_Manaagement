import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { ReactNode } from 'react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthorsPage } from '../features/catalog/AuthorsPage';
import { PublicCatalogPage } from '../features/catalog/PublicCatalogPage';
import { StaffCatalogPage } from '../features/catalog/StaffCatalogPage';
import { catalogService } from '../features/catalog/catalogService';
import { CopyManagementPage } from '../features/copies/CopyManagementPage';
import { copyService } from '../features/copies/copyService';

vi.mock('../hooks/useAuth', () => ({
  useAuth: () => ({ user: { role: 'Assistant' } }),
}));

vi.mock('../features/catalog/catalogService', () => ({
  catalogService: {
    listResources: vi.fn(),
    getResource: vi.fn(),
    createResource: vi.fn(),
    updateResource: vi.fn(),
    archiveResource: vi.fn(),
    deleteResource: vi.fn(),
    replaceResourceAuthors: vi.fn(),
    listAuthors: vi.fn(),
    getAuthor: vi.fn(),
    createAuthor: vi.fn(),
    updateAuthor: vi.fn(),
    listResourceTypes: vi.fn(),
    listSubjectCategories: vi.fn(),
    searchPublicCatalog: vi.fn(),
    getPublicResource: vi.fn(),
  },
}));

vi.mock('../features/copies/copyService', () => ({
  copyService: {
    listCopies: vi.fn(),
    getCopy: vi.fn(),
    listResourceCopies: vi.fn(),
    createCopy: vi.fn(),
    updateCopy: vi.fn(),
  },
}));

const mockedCatalogService = vi.mocked(catalogService);
const mockedCopyService = vi.mocked(copyService);

function renderInRouter(element: ReactNode, initialEntry = '/') {
  return render(<MemoryRouter initialEntries={[initialEntry]}>{element}</MemoryRouter>);
}

const emptyPage = {
  items: [],
  page: 1,
  pageSize: 10,
  totalCount: 0,
  totalPages: 0,
  hasPreviousPage: false,
  hasNextPage: false,
};

describe('Task 19 and Task 20 catalog interfaces', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mockedCatalogService.listResources.mockResolvedValue(emptyPage);
    mockedCatalogService.listResourceTypes.mockResolvedValue([
      { resourceTypeId: 1, typeName: 'Book', isActive: true },
    ]);
    mockedCatalogService.listSubjectCategories.mockResolvedValue([
      { subjectCategoryId: 2, subjectName: 'Computing', isActive: true },
    ]);
    mockedCatalogService.listAuthors.mockResolvedValue(emptyPage);
    mockedCopyService.listCopies.mockResolvedValue(emptyPage);
  });

  it('renders anonymous public catalog results and only uses public detail fields', async () => {
    mockedCatalogService.searchPublicCatalog.mockResolvedValue({
      ...emptyPage,
      items: [{
        resourceId: 7,
        title: 'Systems Engineering',
        authors: ['A. Author'],
        resourceTypeName: 'Book',
        subjectCategoryName: 'Computing',
        publicationYear: 2022,
        coverImagePath: null,
        availabilityStatus: 'Available',
      }],
      totalCount: 1,
      totalPages: 1,
    });
    mockedCatalogService.getPublicResource.mockResolvedValue({
      resourceId: 7,
      title: 'Systems Engineering',
      authors: ['A. Author'],
      resourceTypeName: 'Book',
      subjectCategoryName: 'Computing',
      publicationYear: 2022,
      coverImagePath: null,
      availabilityStatus: 'Available',
      publisher: 'Academic Press',
      isbnIssn: null,
    });

    renderInRouter(<PublicCatalogPage />);

    expect(await screen.findByRole('heading', { name: 'Systems Engineering' })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'View details' }));
    expect(await screen.findByText('Academic Press')).toBeInTheDocument();
    expect(screen.queryByText('Shelf location')).not.toBeInTheDocument();
    expect(screen.queryByText('Barcode')).not.toBeInTheDocument();
  });

  it('omits blank public classification IDs rather than sending zero filters', async () => {
    mockedCatalogService.searchPublicCatalog.mockResolvedValue(emptyPage);
    renderInRouter(<PublicCatalogPage />);

    await waitFor(() => {
      expect(mockedCatalogService.searchPublicCatalog).toHaveBeenCalledTimes(1);
    });
    await userEvent.click(screen.getByText('Filter by classification ID'));
    await userEvent.type(screen.getByLabelText('Resource type ID'), ' ');
    await userEvent.click(screen.getByRole('button', { name: 'Search catalog' }));

    await waitFor(() => {
      expect(mockedCatalogService.searchPublicCatalog).toHaveBeenLastCalledWith({
        search: undefined,
        resourceTypeId: undefined,
        subjectCategoryId: undefined,
        page: 1,
        pageSize: 10,
      });
    });
  });

  it('validates resource registration before sending a write request', async () => {
    renderInRouter(<StaffCatalogPage />);
    await userEvent.click(await screen.findByRole('button', { name: 'Add resource' }));
    await userEvent.click(screen.getByRole('button', { name: 'Register resource' }));

    expect(await screen.findByText('Title is required.')).toBeInTheDocument();
    expect(screen.getByText('Select a resource type.')).toBeInTheDocument();
    expect(mockedCatalogService.createResource).not.toHaveBeenCalled();
  });

  it('keeps already-assigned inactive classifications selectable while editing a resource', async () => {
    const summary = {
      resourceId: 31,
      title: 'Archived Classification Example',
      resourceTypeId: 18,
      resourceTypeName: 'Legacy type',
      subjectCategoryId: 19,
      subjectCategoryName: 'Legacy subject',
      publicationYear: 2020,
      shelfLocation: 'B-10',
      coverImagePath: null,
      status: 'Active',
      authors: [],
      totalCopies: 0,
      availableCopies: 0,
    };
    mockedCatalogService.listResources.mockResolvedValue({
      ...emptyPage,
      items: [summary],
      totalCount: 1,
      totalPages: 1,
    });
    mockedCatalogService.getResource.mockResolvedValue({
      ...summary,
      publisher: null,
      isbnIssn: null,
      archivedAt: null,
      createdAt: '2026-12-01T10:00:00Z',
      updatedAt: '2026-12-01T10:00:00Z',
    });

    renderInRouter(<StaffCatalogPage />);
    await userEvent.click(await screen.findByRole('button', { name: 'Archived Classification Example' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Edit resource' }));

    expect(screen.getByRole('option', { name: 'Legacy type (inactive, currently assigned)' })).toBeInTheDocument();
    expect(screen.getByRole('option', { name: 'Legacy subject (inactive, currently assigned)' })).toBeInTheDocument();
  });

  it('creates authors with required names and reports success', async () => {
    mockedCatalogService.createAuthor.mockResolvedValue({ authorId: 12, fullName: 'New Author' });
    mockedCatalogService.listAuthors.mockResolvedValueOnce(emptyPage).mockResolvedValueOnce({
      ...emptyPage,
      items: [{ authorId: 12, fullName: 'New Author' }],
      totalCount: 1,
      totalPages: 1,
    });
    renderInRouter(<AuthorsPage />);
    await userEvent.click(await screen.findByRole('button', { name: 'Add author' }));
    await userEvent.type(screen.getByLabelText(/Full name/), 'New Author');
    await userEvent.click(screen.getByRole('button', { name: 'Save author' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Author registered.');
    expect(mockedCatalogService.createAuthor).toHaveBeenCalledWith('New Author');
  });

  it('keeps copy status read-only while allowing barcode and notes updates', async () => {
    const copy = {
      copyId: 24,
      resourceId: 7,
      resourceTitle: 'Systems Engineering',
      resourceShelfLocation: 'A-12',
      barcode: 'BAR-24',
      status: 'Borrowed' as const,
      notes: null,
      createdAt: '2026-12-01T10:00:00Z',
    };
    mockedCopyService.listCopies.mockResolvedValue({ ...emptyPage, items: [copy], totalCount: 1, totalPages: 1 });
    mockedCopyService.getCopy.mockResolvedValue(copy);
    mockedCopyService.listResourceCopies.mockResolvedValue({
      resourceId: 7,
      resourceTitle: copy.resourceTitle,
      shelfLocation: copy.resourceShelfLocation,
      resourceStatus: 'Active',
      totalCopies: 1,
      availableCopies: 0,
      borrowedCopies: 1,
      reservedCopies: 0,
      damagedCopies: 0,
      lostCopies: 0,
      archivedCopies: 0,
      copies: [copy],
    });
    mockedCopyService.updateCopy.mockResolvedValue({ ...copy, barcode: 'BAR-UPDATED', notes: 'Desk copy' });

    renderInRouter(<CopyManagementPage />);
    await userEvent.click(await screen.findByRole('button', { name: 'View details' }));
    expect(await screen.findByText(/Status is read-only here/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Copy status')).not.toBeInTheDocument();

    fireEvent.change(screen.getByLabelText('Barcode'), { target: { value: 'BAR-UPDATED' } });
    fireEvent.change(screen.getByLabelText('Notes'), { target: { value: 'Desk copy' } });
    await userEvent.click(screen.getByRole('button', { name: 'Save barcode and notes' }));

    await waitFor(() => {
      expect(mockedCopyService.updateCopy).toHaveBeenCalledWith(24, 'BAR-UPDATED', 'Desk copy');
    });
    expect(await screen.findByRole('status')).toHaveTextContent('Copy barcode and notes updated.');
  });
});
