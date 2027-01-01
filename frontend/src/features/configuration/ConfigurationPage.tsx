import { useCallback, useEffect, useState } from 'react';
import { useLocation, useSearchParams } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { configurationService } from './configurationService';
import type { ConfigurationTab } from './configurationTypes';
import { LibrarySettingsPanel } from './LibrarySettingsPanel';
import { LookupListPanel } from './LookupListPanel';
import { MemberCategoriesPanel } from './MemberCategoriesPanel';
import './configuration.css';

const TABS: { id: ConfigurationTab; label: string }[] = [
  { id: 'settings', label: 'Library Settings' },
  { id: 'resource-types', label: 'Resource Types' },
  { id: 'subject-categories', label: 'Subject Categories' },
  { id: 'member-categories', label: 'Member Categories' },
];

function parseTab(raw: string | null): ConfigurationTab {
  if (
    raw === 'settings' ||
    raw === 'resource-types' ||
    raw === 'subject-categories' ||
    raw === 'member-categories'
  ) {
    return raw;
  }
  return 'settings';
}

export function ConfigurationPage() {
  const { user } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();
  const location = useLocation();
  const activeTab = parseTab(searchParams.get('tab'));
  const isManager = user?.role === 'Manager';

  const navNotice = (location.state as { notice?: string } | null)?.notice ?? null;
  const [notice, setNotice] = useState<string | null>(navNotice);

  useEffect(() => {
    if (navNotice) {
      setNotice(navNotice);
    }
  }, [navNotice]);

  const handleTabChange = (tab: ConfigurationTab) => {
    setNotice(null);
    setSearchParams({ tab }, { replace: true });
  };

  const listResourceTypes = useCallback(async (filter: Parameters<typeof configurationService.listResourceTypes>[0]) => {
    const items = await configurationService.listResourceTypes(filter);
    return items.map((rt) => ({ id: rt.resourceTypeId, name: rt.typeName, isActive: rt.isActive }));
  }, []);

  const activateResourceType = useCallback(async (id: number) => {
    const rt = await configurationService.activateResourceType(id);
    return { id: rt.resourceTypeId, name: rt.typeName, isActive: rt.isActive };
  }, []);

  const deactivateResourceType = useCallback(async (id: number) => {
    const rt = await configurationService.deactivateResourceType(id);
    return { id: rt.resourceTypeId, name: rt.typeName, isActive: rt.isActive };
  }, []);

  const listSubjectCategories = useCallback(async (filter: Parameters<typeof configurationService.listSubjectCategories>[0]) => {
    const items = await configurationService.listSubjectCategories(filter);
    return items.map((sc) => ({ id: sc.subjectCategoryId, name: sc.subjectName, isActive: sc.isActive }));
  }, []);

  const activateSubjectCategory = useCallback(async (id: number) => {
    const sc = await configurationService.activateSubjectCategory(id);
    return { id: sc.subjectCategoryId, name: sc.subjectName, isActive: sc.isActive };
  }, []);

  const deactivateSubjectCategory = useCallback(async (id: number) => {
    const sc = await configurationService.deactivateSubjectCategory(id);
    return { id: sc.subjectCategoryId, name: sc.subjectName, isActive: sc.isActive };
  }, []);

  return (
    <div className="config-page">
      <header className="config-header">
        <div>
          <div className="config-header-title-row">
            <h1>Settings &amp; Lookups</h1>
            {!isManager && <span className="pill pill-neutral">Read-only</span>}
          </div>
          <p>
            {isManager
              ? 'Manage the reservation collection window, catalog lookups, and member category policies.'
              : 'View the current reservation collection window, catalog lookups, and member category policies.'}
          </p>
        </div>
      </header>

      <div className="config-tabs" role="tablist" aria-label="Configuration sections">
        {TABS.map((tab) => (
          <button
            key={tab.id}
            id={`config-tab-${tab.id}`}
            type="button"
            role="tab"
            className="config-tab"
            aria-selected={activeTab === tab.id}
            aria-controls={`config-panel-${tab.id}`}
            onClick={() => handleTabChange(tab.id)}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {notice && (
        <div className="alert alert-success config-banner" role="status">
          <span>{notice}</span>
          <button
            type="button"
            className="btn btn-secondary config-btn-sm"
            onClick={() => setNotice(null)}
          >
            Dismiss
          </button>
        </div>
      )}

      <div
        id={`config-panel-${activeTab}`}
        role="tabpanel"
        aria-labelledby={`config-tab-${activeTab}`}
      >
        {activeTab === 'settings' && <LibrarySettingsPanel isManager={isManager} />}

        {activeTab === 'resource-types' && (
          <LookupListPanel
            title="Resource Types"
            singularLabel="Resource Type"
            pluralLabel="Resource Types"
            columnHeader="Type Name"
            createPath="/admin/settings/resource-types/new"
            editPathFor={(id) => `/admin/settings/resource-types/${id}/edit`}
            isManager={isManager}
            emptyNote="Add a resource type so catalog entries can be classified."
            listItems={listResourceTypes}
            activateItem={activateResourceType}
            deactivateItem={deactivateResourceType}
          />
        )}

        {activeTab === 'subject-categories' && (
          <LookupListPanel
            title="Subject Categories"
            singularLabel="Subject Category"
            pluralLabel="Subject Categories"
            columnHeader="Subject Name"
            createPath="/admin/settings/subject-categories/new"
            editPathFor={(id) => `/admin/settings/subject-categories/${id}/edit`}
            isManager={isManager}
            emptyNote="Add a subject category to organize library holdings by discipline."
            listItems={listSubjectCategories}
            activateItem={activateSubjectCategory}
            deactivateItem={deactivateSubjectCategory}
          />
        )}

        {activeTab === 'member-categories' && <MemberCategoriesPanel isManager={isManager} />}
      </div>
    </div>
  );
}
