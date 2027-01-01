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
    uploadCoverImage: vi.fn(),
    replaceResourceAuthors: vi.fn(),
    listAuthors: vi.fn(),
    getAuthor: vi.fn(),
    createAuthor: vi.fn(),
    updateAuthor: vi.fn(),
    listResourceTypes: vi.fn(),
    listSubjectCategories: vi.fn(),
    searchPublicCatalog: vi.fn(),
    getPublicResource: vi.fn(),
    listPublicResourceTypes: vi.fn(),
    listPublicSubjectCategories: vi.fn(),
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
    mockedCatalogService.listPublicResourceTypes.mockResolvedValue([
      { id: 1, name: 'Book' },
      { id: 2, name: 'Journal' },
    ]);
    mockedCatalogService.listPublicSubjectCategories.mockResolvedValue([
      { id: 2, name: 'Computing' },
      { id: 3, name: 'Soil Science' },
    ]);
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
        coverImagePath: '/uploads/covers/systems.png',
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
      coverImagePath: '/uploads/covers/systems.png',
      availabilityStatus: 'Available',
      publisher: 'Academic Press',
      isbnIssn: null,
    });

    renderInRouter(<PublicCatalogPage />);

    expect(await screen.findByRole('heading', { name: 'Systems Engineering' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Discover selected resources' })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'View details for Systems Engineering' }));
    expect(await screen.findByText('Academic Press')).toBeInTheDocument();
    const coverImages = screen.getAllByAltText('Cover of Systems Engineering');
    expect(coverImages).toHaveLength(2);
    coverImages.forEach((img) => expect(img).toHaveAttribute('src', '/uploads/covers/systems.png'));
    expect(screen.queryByText('Shelf location')).not.toBeInTheDocument();
    expect(screen.queryByText('Barcode')).not.toBeInTheDocument();
  });

  it('filters the public catalog using dropdown options and switches to browse mode on search', async () => {
    mockedCatalogService.searchPublicCatalog.mockResolvedValue(emptyPage);
    renderInRouter(<PublicCatalogPage />);

    await waitFor(() => {
      expect(mockedCatalogService.searchPublicCatalog).toHaveBeenCalledTimes(1);
    });
    expect(mockedCatalogService.searchPublicCatalog).toHaveBeenLastCalledWith({
      search: undefined,
      resourceTypeId: undefined,
      subjectCategoryId: undefined,
      page: 1,
      pageSize: 4,
    });

    await userEvent.selectOptions(await screen.findByLabelText('Resource type'), '1');
    await userEvent.selectOptions(await screen.findByLabelText('Subject category'), '3');
    await userEvent.type(screen.getByLabelText('Search by title or author'), 'Soil');
    await userEvent.click(screen.getByRole('button', { name: 'Search' }));

    await waitFor(() => {
      expect(mockedCatalogService.searchPublicCatalog).toHaveBeenLastCalledWith({
        search: 'Soil',
        resourceTypeId: 1,
        subjectCategoryId: 3,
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

  it('uploads a local JPG/PNG cover image from the file picker and allows removing it', async () => {
    mockedCatalogService.uploadCoverImage.mockResolvedValue({
      coverImagePath: '/uploads/covers/abc123.png',
    });

    renderInRouter(<StaffCatalogPage />);
    await userEvent.click(await screen.findByRole('button', { name: 'Add resource' }));

    const fileInput = screen.getByLabelText('Cover image') as HTMLInputElement;
    expect(fileInput).toHaveAttribute('type', 'file');
    expect(fileInput).toHaveAttribute('accept', '.jpg,.jpeg,.png,image/jpeg,image/png');

    const badFile = new File(['hello'], 'notes.txt', { type: 'text/plain' });
    fireEvent.change(fileInput, { target: { files: [badFile] } });
    expect(await screen.findByRole('alert')).toHaveTextContent('Only .jpg, .jpeg, and .png image files are allowed.');
    expect(mockedCatalogService.uploadCoverImage).not.toHaveBeenCalled();

    const validImage = new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], 'cover.png', { type: 'image/png' });
    fireEvent.change(fileInput, { target: { files: [validImage] } });

    await waitFor(() => {
      expect(mockedCatalogService.uploadCoverImage).toHaveBeenCalledWith(validImage);
    });
    expect(await screen.findByText('Uploaded: cover.png')).toBeInTheDocument();
    expect(screen.getByAltText('Selected resource cover preview')).toHaveAttribute('src', '/uploads/covers/abc123.png');

    await userEvent.click(screen.getByRole('button', { name: 'Remove photo' }));
    expect(screen.queryByAltText('Selected resource cover preview')).not.toBeInTheDocument();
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
      publisher: 'Ethiopian Highlands Press',
      isbnIssn: '978-99944-92-31-2',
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
      archivedAt: null,
      createdAt: '2026-12-01T10:00:00Z',
      updatedAt: '2026-12-01T10:00:00Z',
    });

    renderInRouter(<StaffCatalogPage />);
    expect(await screen.findByRole('heading', { name: 'Resource management' })).toBeInTheDocument();
    expect(await screen.findByText('Ethiopian Highlands Press')).toBeInTheDocument();
    expect(screen.getByText('978-99944-92-31-2')).toBeInTheDocument();
    expect(screen.getByText('Showing 1–1 of 1 resource')).toBeInTheDocument();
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
